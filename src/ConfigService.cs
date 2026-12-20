using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace ScreenDock
{
    internal static class ConfigService
    {
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 };
        private static readonly object ConfigLock = new object();

        private static string _configPath;
        private static DateTime _lastConfigWriteUtc = DateTime.MinValue;

        internal static DockConfig Current = new DockConfig();
        internal static volatile bool ForceRefreshAll = false;

        internal static void Init(string baseDir)
        {
            _configPath = Path.Combine(baseDir, "config.json");
            ReloadIfChanged();
        }

        internal static void ReloadIfChanged()
        {
            lock (ConfigLock)
            {
                try
                {
                    if (!File.Exists(_configPath))
                    {
                        Save(Current);
                        return;
                    }
                    DateTime wt = File.GetLastWriteTimeUtc(_configPath);
                    if (wt > _lastConfigWriteUtc)
                    {
                        string raw = File.ReadAllText(_configPath, Encoding.UTF8);
                        DockConfig parsed = Json.Deserialize<DockConfig>(raw);
                        if (parsed != null)
                        {
                            if (parsed.hiddenProcesses == null) parsed.hiddenProcesses = new List<string>();
                            if (parsed.hiddenTitleKeywords == null) parsed.hiddenTitleKeywords = new List<string>();
                            if (parsed.dashboardPort <= 0) parsed.dashboardPort = 29055;
                            if (string.IsNullOrWhiteSpace(parsed.language)) parsed.language = "ar";
                            if (string.IsNullOrWhiteSpace(parsed.cssPreset)) parsed.cssPreset = "obsidian";
                            if (parsed.customCss == null) parsed.customCss = "";
                            if (string.IsNullOrWhiteSpace(parsed.leftAccentHex)) parsed.leftAccentHex = "#22D3EE";
                            if (string.IsNullOrWhiteSpace(parsed.midAccentHex)) parsed.midAccentHex = "#60A5FA";
                            if (string.IsNullOrWhiteSpace(parsed.rightAccentHex)) parsed.rightAccentHex = "#FBBF24";
                            if (string.IsNullOrWhiteSpace(parsed.keyBgHex)) parsed.keyBgHex = "#14171D";
                            if (parsed.keyRadius < 0 || parsed.keyRadius > 32) parsed.keyRadius = 14;
                            if (parsed.keyBorderWidth < 1 || parsed.keyBorderWidth > 10) parsed.keyBorderWidth = 5;
                            if (string.IsNullOrWhiteSpace(parsed.activeStripScreen)) parsed.activeStripScreen = "right";
                            if (string.IsNullOrWhiteSpace(parsed.braveToken)) parsed.braveToken = GenerateToken();
                            if (string.IsNullOrWhiteSpace(parsed.braveFaviconMode)) parsed.braveFaviconMode = "real";
                            if (string.IsNullOrWhiteSpace(parsed.braveIncognitoMode)) parsed.braveIncognitoMode = "hide";
                            if (parsed.braveHiddenDomains == null) parsed.braveHiddenDomains = new List<string> { "1password.com" };
                            if (parsed.braveWorkspaces == null) parsed.braveWorkspaces = new List<BraveWorkspace>();
                            Current = parsed;
                            _lastConfigWriteUtc = wt;
                            ForceRefreshAll = true;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Program.Log("Config reload error: " + ex.Message);
                }
            }
        }

        internal static void Save(DockConfig cfg)
        {
            lock (ConfigLock)
            {
                try
                {
                    if (cfg.hiddenProcesses == null) cfg.hiddenProcesses = new List<string>();
                    if (cfg.hiddenTitleKeywords == null) cfg.hiddenTitleKeywords = new List<string>();
                    if (cfg.braveHiddenDomains == null) cfg.braveHiddenDomains = new List<string>();
                    if (cfg.braveWorkspaces == null) cfg.braveWorkspaces = new List<BraveWorkspace>();
                    if (string.IsNullOrWhiteSpace(cfg.braveToken)) cfg.braveToken = GenerateToken();
                    if (string.IsNullOrWhiteSpace(cfg.braveFaviconMode)) cfg.braveFaviconMode = "real";
                    if (string.IsNullOrWhiteSpace(cfg.braveIncognitoMode)) cfg.braveIncognitoMode = "hide";
                    if (cfg.dashboardPort <= 0) cfg.dashboardPort = 29055;
                    File.WriteAllText(_configPath, FormatJson(cfg), Encoding.UTF8);
                    Current = cfg;
                    _lastConfigWriteUtc = File.GetLastWriteTimeUtc(_configPath);
                    ForceRefreshAll = true;
                }
                catch (Exception ex)
                {
                    Program.Log("Config save error: " + ex.Message);
                }
            }
        }

        internal static string ResolveDisplay(string role)
        {
            if (string.IsNullOrWhiteSpace(role)) role = "left";

            // Literal Windows display device name (e.g. \\.\DISPLAY4)
            if (role.StartsWith(@"\\.\DISPLAY", StringComparison.OrdinalIgnoreCase))
            {
                return role;
            }

            // Dynamic auto-index (e.g. "auto:0", "auto:1", "auto:2", ...)
            if (role.StartsWith("auto:", StringComparison.OrdinalIgnoreCase))
            {
                int idx;
                if (int.TryParse(role.Substring(5), out idx) && idx >= 0)
                {
                    var allMons = WindowManager.GetConnectedMonitorsSorted();
                    if (allMons.Count == 0) return @"\\.\DISPLAY1";
                    if (idx >= allMons.Count) idx = allMons.Count - 1;
                    return allMons[idx].deviceName;
                }
            }

            string configured = role == "left"
                ? Current.leftDisplay
                : (role == "mid" ? Current.middleDisplay : (role == "right" ? Current.rightDisplay : "auto"));

            if (!string.IsNullOrWhiteSpace(configured) && !configured.Equals("auto", StringComparison.OrdinalIgnoreCase))
            {
                return configured;
            }

            var mons = WindowManager.GetConnectedMonitorsSorted();
            if (mons.Count == 0) return @"\\.\DISPLAY1";
            if (mons.Count == 1) return mons[0].deviceName;
            if (mons.Count == 2)
            {
                int primaryIdx = mons.FindIndex(m => m.isPrimary);
                if (primaryIdx < 0) primaryIdx = 0;
                int otherIdx = primaryIdx == 0 ? 1 : 0;
                return role == "mid" ? mons[primaryIdx].deviceName : mons[otherIdx].deviceName;
            }

            if (role == "left") return mons[0].deviceName;
            if (role == "mid") return mons[1].deviceName;
            return mons[mons.Count - 1].deviceName;
        }

        internal static int GetFriendlyScreenNumber(string displayDevice)
        {
            if (string.Equals(displayDevice, ResolveDisplay("mid"), StringComparison.OrdinalIgnoreCase)) return 1;
            if (string.Equals(displayDevice, ResolveDisplay("left"), StringComparison.OrdinalIgnoreCase)) return 2;
            if (string.Equals(displayDevice, ResolveDisplay("right"), StringComparison.OrdinalIgnoreCase)) return 3;
            var mons = WindowManager.GetConnectedMonitorsSorted();
            int idx = mons.FindIndex(m => string.Equals(m.deviceName, displayDevice, StringComparison.OrdinalIgnoreCase));
            return idx >= 0 ? (idx + 1) : 1;
        }

        private static string FormatJson(DockConfig cfg)
        {
            Func<List<string>, string> fmtList = list =>
                list.Count == 0
                    ? "[]"
                    : "[\n    " + string.Join(",\n    ", list.Select(s => Json.Serialize(s))) + "\n  ]";

            return "{\n" +
                "  \"leftDisplay\": " + Json.Serialize(cfg.leftDisplay ?? "auto") + ",\n" +
                "  \"middleDisplay\": " + Json.Serialize(cfg.middleDisplay ?? "auto") + ",\n" +
                "  \"rightDisplay\": " + Json.Serialize(cfg.rightDisplay ?? "auto") + ",\n" +
                "  \"activeStripScreen\": " + Json.Serialize(cfg.activeStripScreen ?? "right") + ",\n" +
                "  \"pollIntervalMs\": " + cfg.pollIntervalMs + ",\n" +
                "  \"longPressMinimizeMs\": " + cfg.longPressMinimizeMs + ",\n" +
                "  \"doubleTapWindowMs\": " + cfg.doubleTapWindowMs + ",\n" +
                "  \"showMinimized\": " + (cfg.showMinimized ? "true" : "false") + ",\n" +
                "  \"enableDashboard\": " + (cfg.enableDashboard ? "true" : "false") + ",\n" +
                "  \"dashboardPort\": " + cfg.dashboardPort + ",\n" +
                "  \"language\": " + Json.Serialize(cfg.language ?? "ar") + ",\n" +
                "  \"cssPreset\": " + Json.Serialize(cfg.cssPreset ?? "obsidian") + ",\n" +
                "  \"customCss\": " + Json.Serialize(cfg.customCss ?? "") + ",\n" +
                "  \"leftAccentHex\": " + Json.Serialize(cfg.leftAccentHex ?? "#22D3EE") + ",\n" +
                "  \"midAccentHex\": " + Json.Serialize(cfg.midAccentHex ?? "#60A5FA") + ",\n" +
                "  \"rightAccentHex\": " + Json.Serialize(cfg.rightAccentHex ?? "#FBBF24") + ",\n" +
                "  \"keyBgHex\": " + Json.Serialize(cfg.keyBgHex ?? "#14171D") + ",\n" +
                "  \"keyRadius\": " + cfg.keyRadius + ",\n" +
                "  \"keyBorderWidth\": " + cfg.keyBorderWidth + ",\n" +
                "  \"showFooterScreen\": " + (cfg.showFooterScreen ? "true" : "false") + ",\n" +
                "  \"hiddenProcesses\": " + fmtList(cfg.hiddenProcesses) + ",\n" +
                "  \"hiddenTitleKeywords\": " + fmtList(cfg.hiddenTitleKeywords) + ",\n" +
                "  \"braveToken\": " + Json.Serialize(cfg.braveToken ?? "") + ",\n" +
                "  \"braveFaviconMode\": " + Json.Serialize(cfg.braveFaviconMode ?? "real") + ",\n" +
                "  \"braveIncognitoMode\": " + Json.Serialize(cfg.braveIncognitoMode ?? "hide") + ",\n" +
                "  \"braveHideIncognitoAudio\": " + (cfg.braveHideIncognitoAudio ? "true" : "false") + ",\n" +
                "  \"braveBlockIncognitoCommands\": " + (cfg.braveBlockIncognitoCommands ? "true" : "false") + ",\n" +
                "  \"braveObsSafeMode\": " + (cfg.braveObsSafeMode ? "true" : "false") + ",\n" +
                "  \"braveHiddenDomains\": " + fmtList(cfg.braveHiddenDomains ?? new List<string>()) + ",\n" +
                "  \"braveWorkspaces\": " + Json.Serialize(cfg.braveWorkspaces ?? new List<BraveWorkspace>()) + "\n" +
                "}\n";
        }

        internal static string GenerateToken()
        {
            return Guid.NewGuid().ToString("N").Substring(0, 24);
        }
    }
}
