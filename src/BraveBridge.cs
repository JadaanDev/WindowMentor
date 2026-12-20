using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace ScreenDock
{
    internal static class BraveBridge
    {
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 };
        private static readonly object StateLock = new object();
        private static readonly SemaphoreSlim WsSendLock = new SemaphoreSlim(1, 1);

        private static WebSocket _activeSocket;
        private static bool _connected;
        private static string _extensionVersion = "";
        private static string _browserName = "brave";
        private static DateTime _lastSeenUtc = DateTime.MinValue;
        private static int _lastLatencyMs = 0;
        private static bool _sensitiveExposed = false;
        private static long _stateVersion = 0;

        private static List<BraveWindowInfo> _windows = new List<BraveWindowInfo>();
        private static List<BraveTabInfo> _tabs = new List<BraveTabInfo>();
        private static List<BraveGroupInfo> _groups = new List<BraveGroupInfo>();

        internal static bool IsConnected
        {
            get { lock (StateLock) { return _connected && _activeSocket != null && _activeSocket.State == WebSocketState.Open; } }
        }

        internal static long StateVersion
        {
            get { lock (StateLock) { return _stateVersion; } }
        }

        internal static bool SensitiveExposed
        {
            get { lock (StateLock) { return _sensitiveExposed; } }
        }

        internal static string EnsureToken()
        {
            if (string.IsNullOrWhiteSpace(ConfigService.Current.braveToken))
            {
                var cfg = Json.Deserialize<DockConfig>(Json.Serialize(ConfigService.Current));
                cfg.braveToken = ConfigService.GenerateToken();
                ConfigService.Save(cfg);
            }
            return ConfigService.Current.braveToken;
        }

        internal static string RotateToken()
        {
            var cfg = Json.Deserialize<DockConfig>(Json.Serialize(ConfigService.Current));
            cfg.braveToken = ConfigService.GenerateToken();
            ConfigService.Save(cfg);
            return cfg.braveToken;
        }

        internal static async Task HandleWebSocketAsync(HttpListenerContext ctx)
        {
            string expected = EnsureToken();
            string provided = ctx.Request.QueryString["token"] ?? "";

            if (!string.IsNullOrEmpty(expected) && !string.Equals(provided, expected, StringComparison.Ordinal))
            {
                ctx.Response.StatusCode = 401;
                ctx.Response.Close();
                return;
            }

            HttpListenerWebSocketContext wsCtx;
            try
            {
                wsCtx = await ctx.AcceptWebSocketAsync(null);
            }
            catch (Exception ex)
            {
                Program.Log("Brave WS accept error: " + ex.Message);
                try { ctx.Response.StatusCode = 500; ctx.Response.Close(); } catch { }
                return;
            }

            WebSocket socket = wsCtx.WebSocket;
            WebSocket previous = null;
            lock (StateLock)
            {
                previous = _activeSocket;
                _activeSocket = socket;
                _connected = true;
                _lastSeenUtc = DateTime.UtcNow;
                _stateVersion++;
            }

            if (previous != null && previous != socket)
            {
                try { previous.Abort(); } catch { }
            }

            Program.Log("Brave Extension connected via WebSocket.");
            PushSettingsToExtension();

            byte[] buffer = new byte[128 * 1024];
            var sb = new StringBuilder();
            try
            {
                while (socket.State == WebSocketState.Open)
                {
                    WebSocketReceiveResult res = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                    if (res.MessageType == WebSocketMessageType.Close) break;
                    if (res.MessageType != WebSocketMessageType.Text) continue;

                    sb.Append(Encoding.UTF8.GetString(buffer, 0, res.Count));
                    if (!res.EndOfMessage) continue;

                    string msg = sb.ToString();
                    sb.Clear();
                    HandleIncomingMessage(socket, msg);
                }
            }
            catch (Exception ex)
            {
                Program.Log("Brave WS loop ended: " + ex.Message);
            }
            finally
            {
                lock (StateLock)
                {
                    if (_activeSocket == socket)
                    {
                        _activeSocket = null;
                        _connected = false;
                        _stateVersion++;
                    }
                }
                try { socket.Dispose(); } catch { }
                Program.Log("Brave Extension disconnected.");
            }
        }

        private static void HandleIncomingMessage(WebSocket socket, string raw)
        {
            Dictionary<string, object> obj;
            try
            {
                obj = Json.Deserialize<Dictionary<string, object>>(raw);
            }
            catch
            {
                return;
            }
            if (obj == null) return;

            string type = GetStr(obj, "type", "");
            lock (StateLock) { _lastSeenUtc = DateTime.UtcNow; }

            if (type == "ping")
            {
                SendJsonAsync(socket, new Dictionary<string, object>
                {
                    { "type", "pong" },
                    { "ts", obj.ContainsKey("ts") ? obj["ts"] : 0 },
                    { "pluginVersion", "2.0.0" }
                });
                return;
            }

            if (type == "hello")
            {
                lock (StateLock)
                {
                    _extensionVersion = GetStr(obj, "version", "1.0.0");
                    _browserName = GetStr(obj, "browser", "brave");
                    _stateVersion++;
                }
                if (obj.ContainsKey("settings") && obj["settings"] is Dictionary<string, object>)
                {
                    ApplySettingsFromDict((Dictionary<string, object>)obj["settings"], false);
                }
                return;
            }

            if (type == "settings_sync")
            {
                if (obj.ContainsKey("settings") && obj["settings"] is Dictionary<string, object>)
                {
                    ApplySettingsFromDict((Dictionary<string, object>)obj["settings"], false);
                }
                return;
            }

            if (type == "command_ack")
            {
                int ms = GetInt(obj, "latencyMs", 0);
                lock (StateLock) { _lastLatencyMs = ms; }
                return;
            }

            if (type == "state_snapshot")
            {
                var wins = ParseWindows(obj.ContainsKey("windows") ? obj["windows"] : null);
                var tabs = ParseTabs(obj.ContainsKey("tabs") ? obj["tabs"] : null);
                var groups = ParseGroups(obj.ContainsKey("groups") ? obj["groups"] : null);
                bool exposed = GetBool(obj, "sensitiveExposed", false);

                lock (StateLock)
                {
                    _windows = wins;
                    _tabs = tabs;
                    _groups = groups;
                    _sensitiveExposed = exposed;
                    _stateVersion++;
                }
            }
        }

        internal static void ApplySettingsFromDict(Dictionary<string, object> s, bool pushBackToExtension)
        {
            if (s == null) return;
            var cfg = Json.Deserialize<DockConfig>(Json.Serialize(ConfigService.Current));
            if (s.ContainsKey("faviconMode")) cfg.braveFaviconMode = GetStr(s, "faviconMode", cfg.braveFaviconMode);
            if (s.ContainsKey("incognitoMode")) cfg.braveIncognitoMode = GetStr(s, "incognitoMode", cfg.braveIncognitoMode);
            if (s.ContainsKey("hideIncognitoAudio")) cfg.braveHideIncognitoAudio = GetBool(s, "hideIncognitoAudio", cfg.braveHideIncognitoAudio);
            if (s.ContainsKey("blockIncognitoCommands")) cfg.braveBlockIncognitoCommands = GetBool(s, "blockIncognitoCommands", cfg.braveBlockIncognitoCommands);
            if (s.ContainsKey("obsSafeMode")) cfg.braveObsSafeMode = GetBool(s, "obsSafeMode", cfg.braveObsSafeMode);
            if (s.ContainsKey("hiddenDomains") && s["hiddenDomains"] is IEnumerable)
            {
                var list = new List<string>();
                foreach (object item in (IEnumerable)s["hiddenDomains"])
                {
                    string v = Convert.ToString(item);
                    if (!string.IsNullOrWhiteSpace(v)) list.Add(v.Trim().ToLowerInvariant());
                }
                cfg.braveHiddenDomains = list;
            }
            ConfigService.Save(cfg);
            lock (StateLock) { _stateVersion++; }
            if (pushBackToExtension) PushSettingsToExtension();
        }

        internal static void PushSettingsToExtension()
        {
            WebSocket sock;
            lock (StateLock) { sock = _activeSocket; }
            if (sock == null || sock.State != WebSocketState.Open) return;

            var c = ConfigService.Current;
            SendJsonAsync(sock, new Dictionary<string, object>
            {
                { "type", "settings_update" },
                { "settings", new Dictionary<string, object>
                    {
                        { "language", c.language ?? "ar" },
                        { "faviconMode", c.braveFaviconMode ?? "real" },
                        { "incognitoMode", c.braveIncognitoMode ?? "hide" },
                        { "hideIncognitoAudio", c.braveHideIncognitoAudio },
                        { "blockIncognitoCommands", c.braveBlockIncognitoCommands },
                        { "obsSafeMode", c.braveObsSafeMode },
                        { "hiddenDomains", c.braveHiddenDomains ?? new List<string>() }
                    }
                }
            });
        }

        internal static bool SendCommand(string action, Dictionary<string, object> payload)
        {
            WebSocket sock;
            lock (StateLock) { sock = _activeSocket; }
            if (sock == null || sock.State != WebSocketState.Open) return false;

            SendJsonAsync(sock, new Dictionary<string, object>
            {
                { "type", "command" },
                { "reqId", Guid.NewGuid().ToString("N").Substring(0, 8) },
                { "action", action },
                { "payload", payload ?? new Dictionary<string, object>() }
            });
            return true;
        }

        private static void SendJsonAsync(WebSocket socket, object obj)
        {
            if (socket == null || socket.State != WebSocketState.Open) return;
            byte[] bytes = Encoding.UTF8.GetBytes(Json.Serialize(obj));
            Task.Run(async () =>
            {
                await WsSendLock.WaitAsync();
                try
                {
                    if (socket.State == WebSocketState.Open)
                    {
                        await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
                    }
                }
                catch { }
                finally
                {
                    WsSendLock.Release();
                }
            });
        }

        internal static Dictionary<string, object> GetStatePayload()
        {
            lock (StateLock)
            {
                var c = ConfigService.Current;
                return new Dictionary<string, object>
                {
                    { "connected", _connected && _activeSocket != null && _activeSocket.State == WebSocketState.Open },
                    { "extensionVersion", _extensionVersion },
                    { "browser", _browserName },
                    { "latencyMs", _lastLatencyMs },
                    { "sensitiveExposed", _sensitiveExposed },
                    { "token", EnsureToken() },
                    { "wsUrl", "ws://127.0.0.1:" + c.dashboardPort + "/ws/brave" },
                    { "settings", new Dictionary<string, object>
                        {
                            { "faviconMode", c.braveFaviconMode ?? "real" },
                            { "incognitoMode", c.braveIncognitoMode ?? "hide" },
                            { "hideIncognitoAudio", c.braveHideIncognitoAudio },
                            { "blockIncognitoCommands", c.braveBlockIncognitoCommands },
                            { "obsSafeMode", c.braveObsSafeMode },
                            { "hiddenDomains", c.braveHiddenDomains ?? new List<string>() }
                        }
                    },
                    { "workspaces", c.braveWorkspaces ?? new List<BraveWorkspace>() },
                    { "windows", _windows },
                    { "tabs", _tabs },
                    { "groups", _groups }
                };
            }
        }

        internal static BraveTabInfo ResolveTabForSlot(SlotContext sc)
        {
            lock (StateLock)
            {
                if (_tabs.Count == 0) return null;

                string role = sc.BraveRole ?? "";
                if (role == "brave_audible_tab")
                {
                    var audible = _tabs.FirstOrDefault(t => t.audible);
                    if (audible != null) return audible;
                    return _tabs.FirstOrDefault(t => t.muted) ?? _tabs.FirstOrDefault(t => t.active);
                }

                if (role == "brave_mute_active" || role == "brave_close_tab" || role == "brave_pin_tab" || role == "brave_media_ctrl" || role == "brave_nav")
                {
                    var activeWin = _windows.FirstOrDefault(w => w.focused);
                    if (activeWin != null)
                    {
                        var winActive = _tabs.FirstOrDefault(t => t.windowId == activeWin.id && t.active);
                        if (winActive != null) return winActive;
                    }
                    return _tabs.FirstOrDefault(t => t.active) ?? _tabs.FirstOrDefault();
                }

                // brave_tab slot filtering
                IEnumerable<BraveTabInfo> query = _tabs;
                string filter = (sc.BraveFilter ?? "all").ToLowerInvariant();
                string target = (sc.BraveTarget ?? "").Trim().ToLowerInvariant();

                if (filter == "pinned")
                {
                    query = query.Where(t => t.pinned);
                }
                else if (filter == "domain" && !string.IsNullOrEmpty(target))
                {
                    query = query.Where(t =>
                        (!string.IsNullOrEmpty(t.domain) && t.domain.ToLowerInvariant().Contains(target)) ||
                        (!string.IsNullOrEmpty(t.url) && t.url.ToLowerInvariant().Contains(target)));
                }
                else if (filter == "group" && !string.IsNullOrEmpty(target))
                {
                    var g = _groups.FirstOrDefault(x =>
                        (!string.IsNullOrEmpty(x.title) && x.title.ToLowerInvariant().Contains(target)) ||
                        string.Equals(x.color, target, StringComparison.OrdinalIgnoreCase));
                    if (g != null) query = query.Where(t => t.groupId == g.id);
                    else return null;
                }

                List<BraveTabInfo> list;
                if (!sc.IsStable)
                {
                    list = query.OrderByDescending(t => t.active ? 1 : 0).ThenByDescending(t => t.lastActive).ThenBy(t => t.index).ToList();
                }
                else
                {
                    list = query.OrderBy(t => t.windowId).ThenBy(t => t.index).ToList();
                }

                int idx = Math.Max(0, sc.SlotIndex);
                return idx < list.Count ? list[idx] : null;
            }
        }

        internal static BraveGroupInfo GetGroupForTarget(string target)
        {
            lock (StateLock)
            {
                if (_groups.Count == 0) return null;
                string needle = (target ?? "").Trim().ToLowerInvariant();
                if (!string.IsNullOrEmpty(needle))
                {
                    var exact = _groups.FirstOrDefault(g =>
                        (!string.IsNullOrEmpty(g.title) && g.title.ToLowerInvariant().Contains(needle)) ||
                        string.Equals(g.color, needle, StringComparison.OrdinalIgnoreCase));
                    if (exact != null) return exact;
                }
                return _groups[0];
            }
        }

        internal static int GetGroupTabCount(int groupId)
        {
            lock (StateLock)
            {
                return _tabs.Count(t => t.groupId == groupId);
            }
        }

        internal static int GetAudibleCount()
        {
            lock (StateLock)
            {
                return _tabs.Count(t => t.audible);
            }
        }

        internal static BraveWorkspace GetWorkspaceByTarget(string target)
        {
            var list = ConfigService.Current.braveWorkspaces;
            if (list == null || list.Count == 0) return null;
            if (!string.IsNullOrWhiteSpace(target))
            {
                var found = list.FirstOrDefault(w =>
                    string.Equals(w.id, target, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(w.name, target, StringComparison.OrdinalIgnoreCase));
                if (found != null) return found;
            }
            return list[0];
        }

        internal static void HandleBraveKeyUp(SlotContext sc)
        {
            DateTime now = DateTime.UtcNow;
            double heldMs = (now - sc.KeyDownUtc).TotalMilliseconds;
            bool isLong = heldMs >= ConfigService.Current.longPressMinimizeMs;
            bool isDouble = !isLong && sc.LastTapUtc != DateTime.MinValue && (now - sc.LastTapUtc).TotalMilliseconds <= ConfigService.Current.doubleTapWindowMs;

            if (isLong || isDouble)
            {
                sc.LastTapUtc = DateTime.MinValue;
            }
            else
            {
                sc.LastTapUtc = now;
            }

            string role = sc.BraveRole ?? "";
            int tabId = sc.AssignedTabId;

            if (role == "brave_tab")
            {
                if (string.Equals(sc.BraveFilter, "domain", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(sc.BraveTarget))
                {
                    if (isLong && tabId > 0)
                    {
                        SendCommand("nav", new Dictionary<string, object> { { "tabId", tabId }, { "mode", "reload" } });
                    }
                    else
                    {
                        SendCommand("activate_or_open_domain", new Dictionary<string, object>
                        {
                            { "domain", sc.BraveTarget },
                            { "cycle", isDouble }
                        });
                    }
                    return;
                }

                if (tabId <= 0) return;
                if (isLong)
                {
                    SendCommand("toggle_mute", new Dictionary<string, object> { { "tabId", tabId } });
                }
                else if (isDouble)
                {
                    SendCommand("detach_tab", new Dictionary<string, object> { { "tabId", tabId } });
                }
                else
                {
                    SendCommand("activate_tab", new Dictionary<string, object> { { "tabId", tabId } });
                }
                return;
            }

            if (role == "brave_audible_tab")
            {
                if (isLong) SendCommand("mute_all", null);
                else if (isDouble && tabId > 0) SendCommand("activate_tab", new Dictionary<string, object> { { "tabId", tabId } });
                else SendCommand("toggle_mute", tabId > 0 ? new Dictionary<string, object> { { "tabId", tabId } } : null);
                return;
            }

            if (role == "brave_mute_active")
            {
                if (isLong) SendCommand("unmute_all", null);
                else if (isDouble) SendCommand("mute_all", null);
                else SendCommand("toggle_mute", null);
                return;
            }

            if (role == "brave_media_ctrl")
            {
                if (isLong && tabId > 0) SendCommand("activate_tab", new Dictionary<string, object> { { "tabId", tabId } });
                else SendCommand("media_ctrl", new Dictionary<string, object> { { "op", isDouble ? "skip" : "play_pause" } });
                return;
            }

            if (role == "brave_close_tab")
            {
                if (isLong) SendCommand("close_unpinned", null);
                else if (isDouble) SendCommand("reopen_closed", null);
                else SendCommand("close_tab", null);
                return;
            }

            if (role == "brave_pin_tab")
            {
                if (isLong) SendCommand("detach_tab", null);
                else if (isDouble) SendCommand("duplicate_tab", null);
                else SendCommand("toggle_pin", null);
                return;
            }

            if (role == "brave_new_tab")
            {
                var p = new Dictionary<string, object>();
                if (!string.IsNullOrWhiteSpace(sc.BraveTarget)) p["url"] = sc.BraveTarget;
                if (isDouble) p["newWindow"] = true;
                if (isLong) { p["newWindow"] = true; p["incognito"] = true; }
                SendCommand("new_tab", p);
                return;
            }

            if (role == "brave_nav")
            {
                string mode = string.IsNullOrWhiteSpace(sc.BraveTarget) ? "reload" : sc.BraveTarget;
                if (isDouble && mode == "reload") mode = "hard_reload";
                SendCommand("nav", new Dictionary<string, object> { { "mode", mode } });
                return;
            }

            if (role == "brave_cycle_group")
            {
                var p = new Dictionary<string, object>();
                if (!string.IsNullOrWhiteSpace(sc.BraveTarget)) p["groupName"] = sc.BraveTarget;
                SendCommand(isLong ? "toggle_group_collapse" : "cycle_group", p);
                return;
            }

            if (role == "brave_workspace")
            {
                var ws = GetWorkspaceByTarget(sc.BraveTarget);
                if (ws == null || ws.urls == null || ws.urls.Count == 0) return;
                var p = new Dictionary<string, object>
                {
                    { "urls", ws.urls },
                    { "newWindow", isDouble }
                };
                SendCommand(isLong ? "close_workspace" : "open_workspace", p);
                return;
            }

            if (role == "brave_panic_hide")
            {
                SendCommand("panic_hide", new Dictionary<string, object> { { "toggleObsSafeMode", isLong } });
                return;
            }

            if (role == "brave_privacy_toggle")
            {
                if (isDouble) SendCommand("block_current_domain", null);
                else SendCommand("privacy_cycle", null);
                return;
            }
        }

        private static List<BraveWindowInfo> ParseWindows(object raw)
        {
            var list = new List<BraveWindowInfo>();
            var arr = raw as IEnumerable;
            if (arr == null) return list;
            foreach (object item in arr)
            {
                var d = item as Dictionary<string, object>;
                if (d == null) continue;
                list.Add(new BraveWindowInfo
                {
                    id = GetInt(d, "id", 0),
                    focused = GetBool(d, "focused", false),
                    incognito = GetBool(d, "incognito", false),
                    state = GetStr(d, "state", "normal"),
                    left = GetInt(d, "left", 0),
                    top = GetInt(d, "top", 0),
                    width = GetInt(d, "width", 0),
                    height = GetInt(d, "height", 0)
                });
            }
            return list;
        }

        private static List<BraveGroupInfo> ParseGroups(object raw)
        {
            var list = new List<BraveGroupInfo>();
            var arr = raw as IEnumerable;
            if (arr == null) return list;
            foreach (object item in arr)
            {
                var d = item as Dictionary<string, object>;
                if (d == null) continue;
                list.Add(new BraveGroupInfo
                {
                    id = GetInt(d, "id", -1),
                    windowId = GetInt(d, "windowId", 0),
                    title = GetStr(d, "title", ""),
                    color = GetStr(d, "color", "grey"),
                    collapsed = GetBool(d, "collapsed", false)
                });
            }
            return list;
        }

        private static List<BraveTabInfo> ParseTabs(object raw)
        {
            var list = new List<BraveTabInfo>();
            var arr = raw as IEnumerable;
            if (arr == null) return list;
            foreach (object item in arr)
            {
                var d = item as Dictionary<string, object>;
                if (d == null) continue;
                list.Add(new BraveTabInfo
                {
                    id = GetInt(d, "id", 0),
                    windowId = GetInt(d, "windowId", 0),
                    index = GetInt(d, "index", 0),
                    title = GetStr(d, "title", ""),
                    url = GetStr(d, "url", ""),
                    domain = GetStr(d, "domain", ""),
                    active = GetBool(d, "active", false),
                    pinned = GetBool(d, "pinned", false),
                    audible = GetBool(d, "audible", false),
                    muted = GetBool(d, "muted", false),
                    incognito = GetBool(d, "incognito", false),
                    groupId = GetInt(d, "groupId", -1),
                    masked = GetBool(d, "masked", false),
                    sensitive = GetBool(d, "sensitive", false),
                    favIconDataUrl = GetStr(d, "favIconDataUrl", ""),
                    lastActive = GetLong(d, "lastActive", 0)
                });
            }
            return list;
        }

        private static string GetStr(Dictionary<string, object> d, string k, string def)
        {
            return (d != null && d.ContainsKey(k) && d[k] != null) ? Convert.ToString(d[k]) : def;
        }

        private static int GetInt(Dictionary<string, object> d, string k, int def)
        {
            int v;
            return (d != null && d.ContainsKey(k) && d[k] != null && int.TryParse(Convert.ToString(d[k]), out v)) ? v : def;
        }

        private static long GetLong(Dictionary<string, object> d, string k, long def)
        {
            long v;
            return (d != null && d.ContainsKey(k) && d[k] != null && long.TryParse(Convert.ToString(d[k]), out v)) ? v : def;
        }

        private static bool GetBool(Dictionary<string, object> d, string k, bool def)
        {
            bool v;
            return (d != null && d.ContainsKey(k) && d[k] != null && bool.TryParse(Convert.ToString(d[k]), out v)) ? v : def;
        }
    }
}
