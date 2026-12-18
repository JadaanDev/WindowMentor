using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace ScreenDock
{
    internal static class TitleParser
    {
        internal static bool IsBlockedByPrivacy(string procName, string rawTitle)
        {
            var cfg = ConfigService.Current;
            if (cfg.hiddenProcesses != null)
            {
                foreach (string p in cfg.hiddenProcesses)
                {
                    if (!string.IsNullOrWhiteSpace(p) &&
                        procName.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }
            }
            if (cfg.hiddenTitleKeywords != null)
            {
                foreach (string kw in cfg.hiddenTitleKeywords)
                {
                    if (!string.IsNullOrWhiteSpace(kw) &&
                        rawTitle.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        internal static void ParseFriendlyTitle(string procName, string rawTitle, out string badge, out string primary, out string secondary)
        {
            string p = (procName ?? "").ToLowerInvariant();
            string clean = Regex.Replace(rawTitle.Trim(), @"^(\(\d+\+?\)\s*|[●•\*]\s*)", "");
            secondary = "";

            if (p.Contains("antigravity"))
            {
                badge = "Antigravity";
                var segs = Regex.Split(clean, @"\s+[-—–]\s+")
                    .Select(s => s.Trim())
                    .Where(s => !string.IsNullOrEmpty(s) &&
                                !s.Equals("Antigravity", StringComparison.OrdinalIgnoreCase) &&
                                !s.Equals("Antigravity IDE", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (segs.Count >= 2)
                {
                    primary = segs[0];
                    secondary = segs[1];
                }
                else
                {
                    primary = segs.Count == 1 ? segs[0] : "Antigravity";
                }
                return;
            }

            if (p == "code" || p == "cursor" || p == "windsurf")
            {
                badge = p == "code" ? "VS Code" : (p == "cursor" ? "Cursor" : "Windsurf");
                string[] segs = clean.Split(new[] { " - ", " — ", " – " }, StringSplitOptions.RemoveEmptyEntries);
                if (segs.Length >= 3)
                {
                    primary = segs[segs.Length - 2].Trim();
                    secondary = segs[0].Trim();
                }
                else
                {
                    primary = segs.Length == 2 ? segs[0].Trim() : clean;
                }
                return;
            }

            if (p == "devenv")
            {
                badge = "VS";
                string stripped = Regex.Replace(clean, @"\s*[-—–]\s*Microsoft Visual Studio.*$", "", RegexOptions.IgnoreCase).Trim();
                primary = string.IsNullOrEmpty(stripped) ? clean : stripped;
                return;
            }

            if (p.Contains("rider") || p.Contains("webstorm") || p.Contains("pycharm") || p.Contains("idea") || p.Contains("goland") || p.Contains("phpstorm"))
            {
                badge = char.ToUpper(p[0]) + p.Substring(1).Replace("64", "");
                string[] segs = clean.Split(new[] { " – ", " - ", " — " }, StringSplitOptions.RemoveEmptyEntries);
                primary = segs.Length >= 1 ? segs[0].Trim() : clean;
                secondary = segs.Length >= 2 ? segs[1].Trim() : "";
                return;
            }

            if (p == "chrome" || p == "msedge" || p == "brave" || p == "firefox" || p == "opera" || p == "arc" || p == "vivaldi")
            {
                badge = p == "msedge" ? "Edge" : (p == "chrome" ? "Chrome" : char.ToUpper(p[0]) + p.Substring(1));
                string stripped = Regex.Replace(clean, @"\s*[-—–]\s*(Google Chrome|Microsoft​?\s*Edge|Brave|Mozilla Firefox|Opera|Arc|Vivaldi).*$", "", RegexOptions.IgnoreCase);
                stripped = Regex.Replace(stripped, @"\s*[-—–]\s*(Personal|Work|Profile \d+|InPrivate|Incognito).*$", "", RegexOptions.IgnoreCase).Trim();
                primary = string.IsNullOrEmpty(stripped) ? badge : stripped;
                return;
            }

            if (p == "windowsterminal" || p == "powershell" || p == "pwsh" || p == "cmd")
            {
                badge = "Terminal";
                string stripped = Regex.Replace(clean, @"^(Administrator:\s*|Windows PowerShell\s*[-—–]?\s*)", "", RegexOptions.IgnoreCase).Trim();
                primary = string.IsNullOrEmpty(stripped) ? "Terminal" : stripped;
                return;
            }

            if (p.StartsWith("obs"))
            {
                badge = "OBS";
                primary = Regex.Replace(clean, @"^OBS\s*[\d\.]*\s*[-—–]?\s*", "", RegexOptions.IgnoreCase).Trim();
                if (string.IsNullOrEmpty(primary)) primary = "OBS Studio";
                return;
            }

            if (p == "resolve")
            {
                badge = "Resolve";
                primary = Regex.Replace(clean, @"^DaVinci Resolve\s*(Studio)?\s*[-—–]?\s*", "", RegexOptions.IgnoreCase).Trim();
                if (string.IsNullOrEmpty(primary)) primary = "DaVinci Resolve";
                return;
            }

            if (p == "discord")
            {
                badge = "Discord";
                primary = Regex.Replace(clean, @"\s*[-—–]\s*Discord$", "", RegexOptions.IgnoreCase).Trim();
                return;
            }

            if (p == "spotify")
            {
                badge = "Spotify";
                primary = clean;
                return;
            }

            if (p == "explorer")
            {
                badge = "Files";
                primary = Regex.Replace(clean, @"\s*[-—–]\s*File Explorer$", "", RegexOptions.IgnoreCase).Trim();
                return;
            }

            badge = string.IsNullOrEmpty(procName) ? "App" : (procName.Length > 12 ? procName.Substring(0, 12) : procName);
            primary = clean;
        }
    }
}
