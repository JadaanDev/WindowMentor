using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace ScreenDock
{
    internal static class DashboardServer
    {
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 };

        internal static async Task StartAsync(CancellationToken ct)
        {
            HttpListener listener = null;
            try
            {
                listener = new HttpListener();
                listener.Prefixes.Add("http://127.0.0.1:" + ConfigService.Current.dashboardPort + "/");
                listener.Start();
                Program.Log("Control Panel listening on http://127.0.0.1:" + ConfigService.Current.dashboardPort + "/");

                using (ct.Register(() => { try { listener.Stop(); } catch { } }))
                {
                    while (!ct.IsCancellationRequested && listener.IsListening)
                    {
                        HttpListenerContext ctx;
                        try
                        {
                            ctx = await listener.GetContextAsync();
                        }
                        catch
                        {
                            break;
                        }
                        Task.Run(() => HandleRequestAsync(ctx));
                    }
                }
            }
            catch (Exception ex)
            {
                Program.Log("Dashboard server error: " + ex.Message);
            }
            finally
            {
                try { if (listener != null) listener.Close(); } catch { }
            }
        }

        private static async Task HandleRequestAsync(HttpListenerContext ctx)
        {
            try
            {
                string path = ctx.Request.Url.AbsolutePath.ToLowerInvariant();
                string method = ctx.Request.HttpMethod.ToUpperInvariant();

                if (path == "/ws/brave" && ctx.Request.IsWebSocketRequest)
                {
                    await BraveBridge.HandleWebSocketAsync(ctx);
                    return;
                }

                ctx.Response.Headers.Add("Access-Control-Allow-Origin", "*");
                ctx.Response.Headers.Add("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
                ctx.Response.Headers.Add("Access-Control-Allow-Headers", "Content-Type, Mcp-Session-Id, X-WM-Token");
                ctx.Response.Headers.Add("Access-Control-Expose-Headers", "Mcp-Session-Id");

                if (method == "OPTIONS")
                {
                    ctx.Response.StatusCode = 204;
                    ctx.Response.Close();
                    return;
                }

                if (method == "GET" && !path.StartsWith("/api/"))
                {
                    string relPath = (path == "/" || path == "/index.html") ? "index.html" : path.TrimStart('/');
                    if (relPath.Contains("..") || relPath.Contains("\\"))
                    {
                        ctx.Response.StatusCode = 400;
                        ctx.Response.Close();
                        return;
                    }

                    string dashDir = Path.Combine(Program.BaseDir, "ui", "dashboard");
                    string filePath = Path.Combine(dashDir, relPath.Replace('/', Path.DirectorySeparatorChar));
                    if (!File.Exists(filePath))
                    {
                        // Fallback to legacy flat ui/ files (e.g. dashboard.html)
                        string legacyName = (path == "/" || path == "/index.html") ? "dashboard.html" : relPath;
                        filePath = Path.Combine(Program.BaseDir, "ui", legacyName.Replace('/', Path.DirectorySeparatorChar));
                    }

                    if (File.Exists(filePath))
                    {
                        string ext = Path.GetExtension(filePath).ToLowerInvariant();
                        string contentType = ext == ".css" ? "text/css; charset=utf-8"
                            : ext == ".js" ? "application/javascript; charset=utf-8"
                            : ext == ".svg" ? "image/svg+xml"
                            : ext == ".png" ? "image/png"
                            : ext == ".ico" ? "image/x-icon"
                            : ext == ".json" ? "application/json; charset=utf-8"
                            : "text/html; charset=utf-8";
                        byte[] bytes = File.ReadAllBytes(filePath);
                        ctx.Response.ContentType = contentType;
                        ctx.Response.ContentLength64 = bytes.Length;
                        await ctx.Response.OutputStream.WriteAsync(bytes, 0, bytes.Length);
                    }
                    else
                    {
                        ctx.Response.StatusCode = 404;
                    }
                    ctx.Response.Close();
                    return;
                }

                if (method == "GET" && path == "/api/state")
                {
                    IntPtr fg = Win32Native.GetForegroundWindow();
                    var windows = WindowManager.EnumerateCandidateWindows(fg).Select(w => new
                    {
                        hwnd = w.Hwnd.ToInt64(),
                        process = w.ProcessName,
                        badge = w.AppBadge,
                        title = w.RawTitle,
                        primary = w.PrimaryLine,
                        secondary = w.SecondaryLine,
                        display = w.DisplayDevice,
                        minimized = w.IsMinimized,
                        focused = w.IsFocused
                    }).ToList();

                    var state = Program.BuildInspectorStatePayload();
                    state["windows"] = windows;
                    await WriteJsonAsync(ctx, 200, state);
                    return;
                }

                if (method == "GET" && path == "/api/monitors")
                {
                    await WriteJsonAsync(ctx, 200, new
                    {
                        monitors = WindowManager.GetConnectedMonitorsSorted(),
                        resolved = new
                        {
                            left = ConfigService.ResolveDisplay("left"),
                            mid = ConfigService.ResolveDisplay("mid"),
                            right = ConfigService.ResolveDisplay("right")
                        }
                    });
                    return;
                }

                if (method == "GET" && path == "/api/styles")
                {
                    await WriteJsonAsync(ctx, 200, new
                    {
                        schemaVersion = ButtonStyleSdk.SchemaVersion,
                        activeProfileId = ConfigService.Current.styleProfileId ?? "window-mentor",
                        profiles = ButtonStyleSdk.GetAllProfiles()
                    });
                    return;
                }

                if (method == "POST" && path == "/api/styles/save")
                {
                    using (var sr = new StreamReader(ctx.Request.InputStream, Encoding.UTF8))
                    {
                        var profile = Json.Deserialize<ButtonStyleProfile>(await sr.ReadToEndAsync());
                        if (profile != null)
                        {
                            var saved = ButtonStyleSdk.SaveUserProfile(profile);
                            await WriteJsonAsync(ctx, 200, new { ok = true, profile = saved, profiles = ButtonStyleSdk.GetAllProfiles() });
                            return;
                        }
                    }
                    await WriteJsonAsync(ctx, 400, new { ok = false, error = "Invalid style profile" });
                    return;
                }

                if (method == "POST" && path == "/api/styles/delete")
                {
                    using (var sr = new StreamReader(ctx.Request.InputStream, Encoding.UTF8))
                    {
                        var req = Json.Deserialize<Dictionary<string, object>>(await sr.ReadToEndAsync());
                        string id = req != null && req.ContainsKey("id") ? Convert.ToString(req["id"]) : "";
                        bool deleted = ButtonStyleSdk.DeleteUserProfile(id);
                        await WriteJsonAsync(ctx, 200, new { ok = deleted, profiles = ButtonStyleSdk.GetAllProfiles() });
                        return;
                    }
                }

                if (method == "POST" && path == "/api/styles/render-preview")
                {
                    using (var sr = new StreamReader(ctx.Request.InputStream, Encoding.UTF8))
                    {
                        var profile = Json.Deserialize<ButtonStyleProfile>(await sr.ReadToEndAsync());
                        if (profile == null) profile = ButtonStyleSdk.FromConfig(ConfigService.Current);
                        await WriteJsonAsync(ctx, 200, new
                        {
                            ok = true,
                            previews = new
                            {
                                window_focused = KeyRenderer.RenderPreviewDataUri(profile, "window_focused"),
                                window_idle = KeyRenderer.RenderPreviewDataUri(profile, "window_idle"),
                                keyboard = KeyRenderer.RenderPreviewDataUri(profile, "keyboard"),
                                @throw = KeyRenderer.RenderPreviewDataUri(profile, "throw")
                            }
                        });
                        return;
                    }
                }

                if (method == "POST" && path == "/api/config")
                {
                    using (var sr = new StreamReader(ctx.Request.InputStream, Encoding.UTF8))
                    {
                        DockConfig updated = Json.Deserialize<DockConfig>(await sr.ReadToEndAsync());
                        if (updated != null)
                        {
                            ConfigService.Save(updated);
                            await WriteJsonAsync(ctx, 200, new { ok = true, config = ConfigService.Current });
                            return;
                        }
                    }
                    await WriteJsonAsync(ctx, 400, new { ok = false, error = "Invalid config payload" });
                    return;
                }

                if (method == "POST" && path == "/api/privacy/toggle")
                {
                    using (var sr = new StreamReader(ctx.Request.InputStream, Encoding.UTF8))
                    {
                        var req = Json.Deserialize<Dictionary<string, object>>(await sr.ReadToEndAsync());
                        string proc = req != null && req.ContainsKey("process") ? Convert.ToString(req["process"]) : "";
                        if (!string.IsNullOrWhiteSpace(proc))
                        {
                            var cfg = Json.Deserialize<DockConfig>(Json.Serialize(ConfigService.Current));
                            if (cfg.hiddenProcesses == null) cfg.hiddenProcesses = new List<string>();
                            int idx = cfg.hiddenProcesses.FindIndex(x => string.Equals(x, proc, StringComparison.OrdinalIgnoreCase));
                            bool added = idx < 0;
                            if (idx >= 0) cfg.hiddenProcesses.RemoveAt(idx);
                            else cfg.hiddenProcesses.Add(proc);
                            ConfigService.Save(cfg);
                            await WriteJsonAsync(ctx, 200, new { ok = true, added = added, hiddenProcesses = cfg.hiddenProcesses });
                            return;
                        }
                    }
                    await WriteJsonAsync(ctx, 400, new { ok = false, error = "Missing process" });
                    return;
                }

                if (method == "POST" && path == "/api/mcp")
                {
                    using (var sr = new StreamReader(ctx.Request.InputStream, Encoding.UTF8))
                    {
                        string body = await sr.ReadToEndAsync();
                        var req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:29001/mcp");
                        req.Method = "POST";
                        req.ContentType = "application/json";
                        req.Accept = "application/json, text/event-stream";
                        string sid = ctx.Request.Headers["Mcp-Session-Id"];
                        if (!string.IsNullOrEmpty(sid)) req.Headers["Mcp-Session-Id"] = sid;
                        req.Timeout = 8000;

                        byte[] reqBytes = Encoding.UTF8.GetBytes(body);
                        using (var reqStream = await req.GetRequestStreamAsync())
                            await reqStream.WriteAsync(reqBytes, 0, reqBytes.Length);

                        using (var resp = (HttpWebResponse)await req.GetResponseAsync())
                        using (var respReader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                        {
                            string respSid = resp.Headers["Mcp-Session-Id"];
                            if (!string.IsNullOrEmpty(respSid)) ctx.Response.Headers["Mcp-Session-Id"] = respSid;
                            byte[] outBytes = Encoding.UTF8.GetBytes(await respReader.ReadToEndAsync());
                            ctx.Response.StatusCode = (int)resp.StatusCode;
                            ctx.Response.ContentType = resp.ContentType ?? "application/json";
                            ctx.Response.ContentLength64 = outBytes.Length;
                            await ctx.Response.OutputStream.WriteAsync(outBytes, 0, outBytes.Length);
                            ctx.Response.Close();
                            return;
                        }
                    }
                }

                if (method == "GET" && path == "/api/brave/state")
                {
                    await WriteJsonAsync(ctx, 200, BraveBridge.GetStatePayload());
                    return;
                }

                if (path == "/api/brave/pair")
                {
                    string tok = method == "POST" ? BraveBridge.RotateToken() : BraveBridge.EnsureToken();
                    await WriteJsonAsync(ctx, 200, new { ok = true, token = tok, wsUrl = "ws://127.0.0.1:" + ConfigService.Current.dashboardPort + "/ws/brave" });
                    return;
                }

                if (method == "GET" && path == "/api/brave/settings")
                {
                    var state = BraveBridge.GetStatePayload();
                    await WriteJsonAsync(ctx, 200, new { ok = true, settings = state["settings"] });
                    return;
                }

                if (method == "POST" && path == "/api/brave/settings")
                {
                    using (var sr = new StreamReader(ctx.Request.InputStream, Encoding.UTF8))
                    {
                        var req = Json.Deserialize<Dictionary<string, object>>(await sr.ReadToEndAsync());
                        if (req != null)
                        {
                            BraveBridge.ApplySettingsFromDict(req, true);
                            await WriteJsonAsync(ctx, 200, new { ok = true, state = BraveBridge.GetStatePayload() });
                            return;
                        }
                    }
                    await WriteJsonAsync(ctx, 400, new { ok = false, error = "Invalid settings payload" });
                    return;
                }

                if (method == "POST" && path == "/api/brave/workspaces")
                {
                    using (var sr = new StreamReader(ctx.Request.InputStream, Encoding.UTF8))
                    {
                        var req = Json.Deserialize<Dictionary<string, object>>(await sr.ReadToEndAsync());
                        if (req != null && req.ContainsKey("workspaces"))
                        {
                            var workspaces = Json.Deserialize<List<BraveWorkspace>>(Json.Serialize(req["workspaces"]));
                            var cfg = Json.Deserialize<DockConfig>(Json.Serialize(ConfigService.Current));
                            cfg.braveWorkspaces = workspaces ?? new List<BraveWorkspace>();
                            ConfigService.Save(cfg);
                            await WriteJsonAsync(ctx, 200, new { ok = true, workspaces = cfg.braveWorkspaces });
                            return;
                        }
                    }
                    await WriteJsonAsync(ctx, 400, new { ok = false, error = "Invalid workspaces payload" });
                    return;
                }

                if (method == "POST" && path == "/api/brave/command")
                {
                    using (var sr = new StreamReader(ctx.Request.InputStream, Encoding.UTF8))
                    {
                        var req = Json.Deserialize<Dictionary<string, object>>(await sr.ReadToEndAsync());
                        string action = req != null && req.ContainsKey("action") ? Convert.ToString(req["action"]) : "";
                        var payload = (req != null && req.ContainsKey("payload") && req["payload"] is Dictionary<string, object>)
                            ? (Dictionary<string, object>)req["payload"]
                            : new Dictionary<string, object>();
                        if (!string.IsNullOrWhiteSpace(action))
                        {
                            bool sent = BraveBridge.SendCommand(action, payload);
                            await WriteJsonAsync(ctx, sent ? 200 : 503, new { ok = sent, error = sent ? "" : "Extension not connected" });
                            return;
                        }
                    }
                    await WriteJsonAsync(ctx, 400, new { ok = false, error = "Missing action" });
                    return;
                }

                if (method == "POST" && path == "/api/focus")
                {
                    using (var sr = new StreamReader(ctx.Request.InputStream, Encoding.UTF8))
                    {
                        var req = Json.Deserialize<Dictionary<string, object>>(await sr.ReadToEndAsync());
                        long hwndVal = req != null && req.ContainsKey("hwnd") ? Convert.ToInt64(req["hwnd"]) : 0;
                        IntPtr target = new IntPtr(hwndVal);
                        if (target != IntPtr.Zero && Win32Native.IsWindow(target))
                        {
                            WindowManager.FocusWindow(target);
                            await WriteJsonAsync(ctx, 200, new { ok = true });
                            return;
                        }
                    }
                    await WriteJsonAsync(ctx, 404, new { ok = false, error = "Window not found" });
                    return;
                }

                ctx.Response.StatusCode = 404;
                ctx.Response.Close();
            }
            catch (Exception ex)
            {
                Program.Log("HTTP error: " + ex.Message);
                try { ctx.Response.StatusCode = 500; ctx.Response.Close(); } catch { }
            }
        }

        private static async Task WriteJsonAsync(HttpListenerContext ctx, int statusCode, object obj)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(Json.Serialize(obj));
            ctx.Response.StatusCode = statusCode;
            ctx.Response.ContentType = "application/json; charset=utf-8";
            ctx.Response.ContentLength64 = bytes.Length;
            await ctx.Response.OutputStream.WriteAsync(bytes, 0, bytes.Length);
            ctx.Response.Close();
        }
    }
}
