using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace ScreenDock
{
    internal static class Program
    {
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 };
        private static readonly ConcurrentDictionary<string, SlotContext> ActiveContexts = new ConcurrentDictionary<string, SlotContext>();
        private static readonly SemaphoreSlim WsSendLock = new SemaphoreSlim(1, 1);

        private static ClientWebSocket _ws;
        private static string _logPath;

        internal static string BaseDir { get; private set; }

        static void Main(string[] args)
        {
            BaseDir = AppDomain.CurrentDomain.BaseDirectory;
            _logPath = Path.Combine(BaseDir, "screendock.log");

            string port = null;
            string pluginUuid = null;
            string registerEvent = null;

            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-port") port = args[i + 1];
                else if (args[i] == "-pluginUUID") pluginUuid = args[i + 1];
                else if (args[i] == "-registerEvent") registerEvent = args[i + 1];
            }

            if (string.IsNullOrEmpty(port) || string.IsNullOrEmpty(pluginUuid) || string.IsNullOrEmpty(registerEvent))
            {
                return;
            }

            ConfigService.Init(BaseDir);
            RunAsync(port, pluginUuid, registerEvent).GetAwaiter().GetResult();
        }

        internal static void Log(string msg)
        {
            try
            {
                File.AppendAllText(_logPath, DateTime.Now.ToString("HH:mm:ss.fff") + " " + msg + Environment.NewLine);
            }
            catch { }
        }

        internal static async Task SendImageAsync(string contextId, string dataUri, CancellationToken ct)
        {
            await SendJsonAsync(new Dictionary<string, object>
            {
                { "event", "setImage" },
                { "context", contextId },
                { "payload", new Dictionary<string, object>
                    {
                        { "image", dataUri },
                        { "target", 0 }
                    }
                }
            }, ct);
        }

        internal static Dictionary<string, object> BuildInspectorStatePayload()
        {
            return new Dictionary<string, object>
            {
                { "type", "state" },
                { "config", ConfigService.Current },
                { "monitors", WindowManager.GetConnectedMonitorsSorted() },
                { "resolved", new Dictionary<string, string>
                    {
                        { "left", ConfigService.ResolveDisplay("left") },
                        { "mid", ConfigService.ResolveDisplay("mid") },
                        { "right", ConfigService.ResolveDisplay("right") }
                    }
                },
                { "dashboardUrl", "http://127.0.0.1:" + ConfigService.Current.dashboardPort + "/" }
            };
        }

        private static async Task RunAsync(string port, string pluginUuid, string registerEvent)
        {
            using (var cts = new CancellationTokenSource())
            using (_ws = new ClientWebSocket())
            {
                try
                {
                    await _ws.ConnectAsync(new Uri("ws://127.0.0.1:" + port), cts.Token);
                    await SendJsonAsync(new Dictionary<string, object>
                    {
                        { "event", registerEvent },
                        { "uuid", pluginUuid }
                    }, cts.Token);

                    Log("Connected to Stream Deck on port " + port);

                    Task pollTask = Task.Run(() => PollLoopAsync(cts.Token));
                    if (ConfigService.Current.enableDashboard)
                    {
                        Task.Run(() => DashboardServer.StartAsync(cts.Token));
                    }
                    await ReceiveLoopAsync(cts.Token);
                    cts.Cancel();
                    try { await pollTask; } catch { }
                }
                catch (Exception ex)
                {
                    Log("Fatal error: " + ex);
                }
            }
        }

        private static async Task SendJsonAsync(object payload, CancellationToken ct)
        {
            if (_ws == null || _ws.State != WebSocketState.Open) return;
            byte[] bytes = Encoding.UTF8.GetBytes(Json.Serialize(payload));
            await WsSendLock.WaitAsync(ct);
            try
            {
                if (_ws.State == WebSocketState.Open)
                {
                    await _ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct);
                }
            }
            finally
            {
                WsSendLock.Release();
            }
        }

        private static async Task ReceiveLoopAsync(CancellationToken ct)
        {
            byte[] buf = new byte[64 * 1024];
            var sb = new StringBuilder();

            while (_ws.State == WebSocketState.Open && !ct.IsCancellationRequested)
            {
                WebSocketReceiveResult res = await _ws.ReceiveAsync(new ArraySegment<byte>(buf), ct);
                if (res.MessageType == WebSocketMessageType.Close) break;

                sb.Append(Encoding.UTF8.GetString(buf, 0, res.Count));
                if (!res.EndOfMessage) continue;

                string message = sb.ToString();
                sb.Clear();

                try
                {
                    var obj = Json.Deserialize<Dictionary<string, object>>(message);
                    if (obj != null) HandleEvent(obj);
                }
                catch (Exception ex)
                {
                    Log("Event parse error: " + ex.Message);
                }
            }
        }

        private static async Task PollLoopAsync(CancellationToken ct)
        {
            int tickCount = 0;
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    if ((tickCount++ % 10) == 0) ConfigService.ReloadIfChanged();
                    if (!ActiveContexts.IsEmpty)
                    {
                        await SlotAssigner.RefreshAllSlotsAsync(ActiveContexts, ct);
                    }
                }
                catch (Exception ex)
                {
                    Log("Poll error: " + ex.Message);
                }

                await Task.Delay(Math.Max(150, ConfigService.Current.pollIntervalMs), ct);
            }
        }

        private static void HandleEvent(Dictionary<string, object> ev)
        {
            string eventName = ev.ContainsKey("event") ? Convert.ToString(ev["event"]) : "";
            string actionUuid = ev.ContainsKey("action") ? Convert.ToString(ev["action"]) : "";
            string contextId = ev.ContainsKey("context") ? Convert.ToString(ev["context"]) : "";

            if (eventName == "willAppear" || eventName == "didReceiveSettings")
            {
                SlotContext sc = ParseActionContext(contextId, actionUuid, ExtractSettingsFromPayload(ev));
                if (sc != null) ActiveContexts[contextId] = sc;
            }
            else if (eventName == "willDisappear")
            {
                SlotContext removed;
                ActiveContexts.TryRemove(contextId, out removed);
            }
            else if (eventName == "propertyInspectorDidAppear")
            {
                SendStateToPropertyInspector(contextId, actionUuid);
            }
            else if (eventName == "sendToPlugin")
            {
                HandleSendToPlugin(contextId, actionUuid, ev);
            }
            else if (eventName == "keyDown")
            {
                SlotContext sc;
                if (ActiveContexts.TryGetValue(contextId, out sc)) sc.KeyDownUtc = DateTime.UtcNow;
            }
            else if (eventName == "keyUp")
            {
                SlotContext sc;
                if (!ActiveContexts.TryGetValue(contextId, out sc)) return;

                if (!string.IsNullOrEmpty(sc.BraveRole))
                {
                    BraveBridge.HandleBraveKeyUp(sc);
                    return;
                }
                if (sc.IsCloseWindow)
                {
                    WindowManager.CloseFocusedWindow();
                    return;
                }
                if (sc.IsMinimizeWindow)
                {
                    WindowManager.MinimizeFocusedWindow();
                    return;
                }
                if (sc.IsStripCycle)
                {
                    WindowManager.CycleStripScreen();
                    return;
                }
                if (sc.IsKeyboardLang)
                {
                    IntPtr fg = Win32Native.GetForegroundWindow();
                    if (fg != IntPtr.Zero && Win32Native.IsWindow(fg))
                    {
                        Win32Native.PostMessage(fg, Win32Native.WM_INPUTLANGCHANGEREQUEST, new IntPtr(Win32Native.INPUTLANGCHANGE_FORWARD), IntPtr.Zero);
                    }
                    return;
                }
                if (sc.IsMaximizeToggle)
                {
                    WindowManager.ToggleMaximizeFocusedWindow();
                    return;
                }
                if (!string.IsNullOrEmpty(sc.ThrowFromRef) && !string.IsNullOrEmpty(sc.ThrowToRef))
                {
                    WindowManager.HandleThrowPair(sc.ThrowFromRef, sc.ThrowToRef);
                    return;
                }
                if (!string.IsNullOrEmpty(sc.ThrowMode))
                {
                    WindowManager.HandleThrowAction(sc.ThrowMode);
                    return;
                }

                if (sc.AssignedHwnd != IntPtr.Zero && Win32Native.IsWindow(sc.AssignedHwnd))
                {
                    DateTime now = DateTime.UtcNow;
                    double heldMs = (now - sc.KeyDownUtc).TotalMilliseconds;
                    if (heldMs >= ConfigService.Current.longPressMinimizeMs)
                    {
                        Win32Native.ShowWindow(sc.AssignedHwnd, Win32Native.SW_MINIMIZE);
                        sc.LastTapUtc = DateTime.MinValue;
                        sc.LastTapHwnd = IntPtr.Zero;
                    }
                    else if (sc.LastTapHwnd == sc.AssignedHwnd && (now - sc.LastTapUtc).TotalMilliseconds <= ConfigService.Current.doubleTapWindowMs)
                    {
                        if (sc.IsPeekMode)
                        {
                            WindowManager.SendWindowBehindUnfocused(sc.AssignedHwnd);
                        }
                        else
                        {
                            WindowManager.MoveWindowToOppositeScreen(sc.AssignedHwnd, sc.ScreenKey);
                        }
                        sc.LastTapUtc = DateTime.MinValue;
                        sc.LastTapHwnd = IntPtr.Zero;
                    }
                    else
                    {
                        WindowManager.FocusWindow(sc.AssignedHwnd);
                        sc.LastTapUtc = now;
                        sc.LastTapHwnd = sc.AssignedHwnd;
                    }
                }
            }
        }

        private static Dictionary<string, object> ExtractSettingsFromPayload(Dictionary<string, object> ev)
        {
            if (ev != null && ev.ContainsKey("payload") && ev["payload"] is Dictionary<string, object>)
            {
                var p = (Dictionary<string, object>)ev["payload"];
                if (p.ContainsKey("settings") && p["settings"] is Dictionary<string, object>)
                    return (Dictionary<string, object>)p["settings"];
            }
            return null;
        }

        private static SlotContext ParseActionContext(string contextId, string actionUuid, Dictionary<string, object> settings)
        {
            if (actionUuid.Equals("com.mdj.screendock.key", StringComparison.OrdinalIgnoreCase))
            {
                string role = (settings != null && settings.ContainsKey("role")) ? Convert.ToString(settings["role"]) : "slot";
                string customAccent = (settings != null && settings.ContainsKey("customAccent")) ? Convert.ToString(settings["customAccent"]) : null;
                if (!string.IsNullOrEmpty(role) && role.StartsWith("brave_", StringComparison.OrdinalIgnoreCase))
                {
                    string bFilter = (settings != null && settings.ContainsKey("braveFilter")) ? Convert.ToString(settings["braveFilter"]) : "all";
                    string bTarget = (settings != null && settings.ContainsKey("braveTarget")) ? Convert.ToString(settings["braveTarget"]) : "";
                    string bMode = (settings != null && settings.ContainsKey("mode")) ? Convert.ToString(settings["mode"]) : "stable";
                    int bSlot = 1;
                    if (settings != null && settings.ContainsKey("slot")) int.TryParse(Convert.ToString(settings["slot"]), out bSlot);
                    if (bSlot < 1) bSlot = 1;
                    if (bSlot > 50) bSlot = 50;
                    return new SlotContext
                    {
                        ContextId = contextId,
                        ActionUuid = actionUuid,
                        BraveRole = role.ToLowerInvariant(),
                        BraveFilter = bFilter,
                        BraveTarget = bTarget,
                        IsStable = !bMode.Equals("recent", StringComparison.OrdinalIgnoreCase),
                        SlotIndex = bSlot - 1,
                        CustomAccentHex = customAccent
                    };
                }
                if (role == "close_window") return new SlotContext { ContextId = contextId, ActionUuid = actionUuid, IsCloseWindow = true, CustomAccentHex = customAccent };
                if (role == "minimize_window") return new SlotContext { ContextId = contextId, ActionUuid = actionUuid, IsMinimizeWindow = true, CustomAccentHex = customAccent };
                if (role == "strip_cycle") return new SlotContext { ContextId = contextId, ActionUuid = actionUuid, IsStripCycle = true, CustomAccentHex = customAccent };
                if (role == "my-keyboard") return new SlotContext { ContextId = contextId, ActionUuid = actionUuid, IsKeyboardLang = true, CustomAccentHex = customAccent };
                if (role == "maximize") return new SlotContext { ContextId = contextId, ActionUuid = actionUuid, IsMaximizeToggle = true, CustomAccentHex = customAccent };
                if (role == "throw_pair")
                {
                    string fromRef = (settings != null && settings.ContainsKey("throwFrom")) ? Convert.ToString(settings["throwFrom"]) : "mid";
                    string toRef = (settings != null && settings.ContainsKey("throwTo")) ? Convert.ToString(settings["throwTo"]) : "right";
                    return new SlotContext { ContextId = contextId, ActionUuid = actionUuid, ThrowFromRef = fromRef, ThrowToRef = toRef, CustomAccentHex = customAccent };
                }
                if (role == "throw_mid_right") return new SlotContext { ContextId = contextId, ActionUuid = actionUuid, ThrowMode = "mid_right", CustomAccentHex = customAccent };
                if (role == "throw_left_right") return new SlotContext { ContextId = contextId, ActionUuid = actionUuid, ThrowMode = "left_right", CustomAccentHex = customAccent };

                string uScreen = (settings != null && settings.ContainsKey("screen")) ? Convert.ToString(settings["screen"]) : "left";
                if (string.IsNullOrWhiteSpace(uScreen)) uScreen = "left";
                string uMode = (settings != null && settings.ContainsKey("mode")) ? Convert.ToString(settings["mode"]) : "stable";
                string tapMode = (settings != null && settings.ContainsKey("tapMode")) ? Convert.ToString(settings["tapMode"]) : "";
                int uSlot = 1;
                if (settings != null && settings.ContainsKey("slot")) int.TryParse(Convert.ToString(settings["slot"]), out uSlot);
                if (uSlot < 1) uSlot = 1;
                if (uSlot > 50) uSlot = 50;

                return new SlotContext
                {
                    ContextId = contextId,
                    ActionUuid = actionUuid,
                    ScreenKey = uScreen,
                    IsStable = !uMode.Equals("recent", StringComparison.OrdinalIgnoreCase),
                    IsPeekMode = tapMode.Equals("peek", StringComparison.OrdinalIgnoreCase),
                    SlotIndex = uSlot - 1,
                    CustomAccentHex = customAccent
                };
            }

            if (actionUuid.Equals("com.mdj.screendock.my-keyboard", StringComparison.OrdinalIgnoreCase))
            {
                string customAccent = (settings != null && settings.ContainsKey("customAccent")) ? Convert.ToString(settings["customAccent"]) : null;
                return new SlotContext { ContextId = contextId, ActionUuid = actionUuid, IsKeyboardLang = true, CustomAccentHex = customAccent };
            }

            // Backwards compatibility for legacy action UUIDs
            if (actionUuid.Equals("com.mdj.screendock.maximize.toggle", StringComparison.OrdinalIgnoreCase))
                return new SlotContext { ContextId = contextId, ActionUuid = actionUuid, IsMaximizeToggle = true };
            if (actionUuid.Equals("com.mdj.screendock.throw.mid.right", StringComparison.OrdinalIgnoreCase))
                return new SlotContext { ContextId = contextId, ActionUuid = actionUuid, ThrowMode = "mid_right" };
            if (actionUuid.Equals("com.mdj.screendock.throw.left.right", StringComparison.OrdinalIgnoreCase))
                return new SlotContext { ContextId = contextId, ActionUuid = actionUuid, ThrowMode = "left_right" };

            string[] parts = actionUuid.Split('.');
            if (parts.Length < 6) return null;
            int num;
            if (!int.TryParse(parts[5], out num) || num < 1 || num > 3) return null;

            return new SlotContext
            {
                ContextId = contextId,
                ActionUuid = actionUuid,
                ScreenKey = parts[3],
                IsStable = parts[4].Equals("stable", StringComparison.OrdinalIgnoreCase),
                SlotIndex = num - 1
            };
        }

        private static void SendStateToPropertyInspector(string contextId, string actionUuid)
        {
            if (string.IsNullOrEmpty(contextId)) return;
            var payload = BuildInspectorStatePayload();
            Task.Run(async () =>
            {
                try
                {
                    await SendJsonAsync(new Dictionary<string, object>
                    {
                        { "event", "sendToPropertyInspector" },
                        { "action", actionUuid },
                        { "context", contextId },
                        { "payload", payload }
                    }, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    Log("sendToPropertyInspector error: " + ex.Message);
                }
            });
        }

        private static void HandleSendToPlugin(string contextId, string actionUuid, Dictionary<string, object> ev)
        {
            try
            {
                if (!ev.ContainsKey("payload") || !(ev["payload"] is Dictionary<string, object>)) return;
                var p = (Dictionary<string, object>)ev["payload"];
                string cmd = p.ContainsKey("command") ? Convert.ToString(p["command"]) : "";

                if (cmd == "getState")
                {
                    SendStateToPropertyInspector(contextId, actionUuid);
                }
                else if (cmd == "openDashboard")
                {
                    Process.Start("http://127.0.0.1:" + ConfigService.Current.dashboardPort + "/");
                }
                else if (cmd == "saveConfig" && p.ContainsKey("config"))
                {
                    DockConfig updated = Json.Deserialize<DockConfig>(Json.Serialize(p["config"]));
                    if (updated != null)
                    {
                        ConfigService.Save(updated);
                        SendStateToPropertyInspector(contextId, actionUuid);
                    }
                }
            }
            catch (Exception ex)
            {
                Log("HandleSendToPlugin error: " + ex.Message);
            }
        }
    }
}
