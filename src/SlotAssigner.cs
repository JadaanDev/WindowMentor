using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ScreenDock
{
    internal static class SlotAssigner
    {
        // Dynamic per-monitor stable slot lists (unlimited monitors & unlimited slots)
        private static readonly Dictionary<string, List<IntPtr>> StableSlotsByDisplay = new Dictionary<string, List<IntPtr>>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<IntPtr, long> LastActiveTicks = new Dictionary<IntPtr, long>();
        private static IntPtr _lastForeground = IntPtr.Zero;
        private static long _activityCounter = 0;

        internal static void RecordActivity(IntPtr hWnd)
        {
            LastActiveTicks[hWnd] = Interlocked.Increment(ref _activityCounter);
        }

        internal static async Task RefreshAllSlotsAsync(ConcurrentDictionary<string, SlotContext> activeContexts, CancellationToken ct)
        {
            IntPtr fg = Win32Native.GetForegroundWindow();
            if (fg != IntPtr.Zero && fg != _lastForeground)
            {
                _lastForeground = fg;
                RecordActivity(fg);
            }

            List<WindowInfo> allWindows = WindowManager.EnumerateCandidateWindows(fg);

            var aliveSet = new HashSet<IntPtr>(allWindows.Select(w => w.Hwnd));
            foreach (IntPtr stale in LastActiveTicks.Keys.Where(k => !aliveSet.Contains(k)).ToList())
            {
                LastActiveTicks.Remove(stale);
            }

            int seedBase = allWindows.Count;
            for (int i = 0; i < allWindows.Count; i++)
            {
                IntPtr h = allWindows[i].Hwnd;
                if (!LastActiveTicks.ContainsKey(h))
                {
                    LastActiveTicks[h] = _activityCounter == 0
                        ? (seedBase - i)
                        : Interlocked.Increment(ref _activityCounter);
                }
            }

            if (ConfigService.ForceRefreshAll)
            {
                ConfigService.ForceRefreshAll = false;
                foreach (var sc in activeContexts.Values) sc.LastRenderSignature = null;
            }

            // Compute highest required stable/recent slot per resolved Windows display device
            var stableNeededByDisp = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var recentNeededByDisp = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var activeDisplays = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (SlotContext sc in activeContexts.Values)
            {
                if (!string.IsNullOrEmpty(sc.BraveRole) || sc.IsKeyboardLang || sc.IsMaximizeToggle || sc.IsCloseWindow || sc.IsMinimizeWindow || sc.IsStripCycle || !string.IsNullOrEmpty(sc.ThrowMode) || !string.IsNullOrEmpty(sc.ThrowToRef)) continue;
                string effectiveKey = sc.ScreenKey == "dynamic_strip" ? (ConfigService.Current.activeStripScreen ?? "right") : sc.ScreenKey;
                string disp = ConfigService.ResolveDisplay(effectiveKey);
                activeDisplays.Add(disp);
                int req = sc.SlotIndex + 1;
                if (sc.IsStable)
                {
                    int prev = stableNeededByDisp.ContainsKey(disp) ? stableNeededByDisp[disp] : 0;
                    if (req > prev) stableNeededByDisp[disp] = req;
                }
                else
                {
                    int prev = recentNeededByDisp.ContainsKey(disp) ? recentNeededByDisp[disp] : 0;
                    if (req > prev) recentNeededByDisp[disp] = req;
                }
            }

            var assignedByDisplay = new Dictionary<string, Dictionary<string, WindowInfo>>(StringComparer.OrdinalIgnoreCase);
            foreach (string disp in activeDisplays)
            {
                int stableCount = stableNeededByDisp.ContainsKey(disp) ? Math.Max(1, stableNeededByDisp[disp]) : 0;
                int recentCount = recentNeededByDisp.ContainsKey(disp) ? Math.Max(1, recentNeededByDisp[disp]) : 0;
                assignedByDisplay[disp] = AssignScreenSlots(disp, stableCount, recentCount, allWindows);
            }

            foreach (SlotContext sc in activeContexts.Values)
            {
                if (!string.IsNullOrEmpty(sc.BraveRole))
                {
                    BraveTabInfo bTab = BraveBridge.ResolveTabForSlot(sc);
                    BraveGroupInfo bGroup = sc.BraveRole == "brave_cycle_group" ? BraveBridge.GetGroupForTarget(sc.BraveTarget) : null;
                    BraveWorkspace bWs = sc.BraveRole == "brave_workspace" ? BraveBridge.GetWorkspaceByTarget(sc.BraveTarget) : null;
                    sc.AssignedTabId = bTab != null ? bTab.id : 0;

                    string bSig = "BRAVE|" + sc.BraveRole + "|" + (BraveBridge.IsConnected ? "ON" : "OFF") + "|" + BraveBridge.StateVersion + "|" +
                        (sc.BraveFilter ?? "") + "|" + (sc.BraveTarget ?? "") + "|" + sc.SlotIndex + "|" +
                        (bTab != null ? (bTab.id + ":" + bTab.title + ":" + (bTab.active ? "A" : "I") + ":" + (bTab.audible ? "S" : "") + ":" + (bTab.muted ? "M" : "") + ":" + (bTab.pinned ? "P" : "")) : "NONE") + "|" +
                        (bGroup != null ? (bGroup.id + ":" + bGroup.title + ":" + (bGroup.collapsed ? "C" : "O")) : "") + "|" +
                        (bWs != null ? (bWs.id + ":" + bWs.name + ":" + (bWs.urls != null ? bWs.urls.Count : 0)) : "") + "|" +
                        (BraveBridge.SensitiveExposed ? "EXP" : "SAFE") + "|" + (ConfigService.Current.braveFaviconMode ?? "real") + "|" +
                        (ConfigService.Current.braveIncognitoMode ?? "hide") + "|" + (sc.CustomAccentHex ?? "") + "|" + ConfigService.Current.keySafeInset;

                    if (bSig != sc.LastRenderSignature)
                    {
                        sc.LastRenderSignature = bSig;
                        await Program.SendImageAsync(sc.ContextId, KeyRenderer.RenderBraveKeyDataUri(sc, bTab, bGroup, bWs), ct);
                    }
                    continue;
                }

                if (sc.IsCloseWindow)
                {
                    string sigClose = "CLOSE|" + (sc.CustomAccentHex ?? "") + "|" + ConfigService.Current.keySafeInset;
                    if (sigClose != sc.LastRenderSignature)
                    {
                        sc.LastRenderSignature = sigClose;
                        await Program.SendImageAsync(sc.ContextId, KeyRenderer.RenderCloseWindowDataUri(sc.CustomAccentHex), ct);
                    }
                    continue;
                }

                if (sc.IsMinimizeWindow)
                {
                    string sigMin = "MIN|" + (sc.CustomAccentHex ?? "") + "|" + ConfigService.Current.keySafeInset;
                    if (sigMin != sc.LastRenderSignature)
                    {
                        sc.LastRenderSignature = sigMin;
                        await Program.SendImageAsync(sc.ContextId, KeyRenderer.RenderMinimizeWindowDataUri(sc.CustomAccentHex), ct);
                    }
                    continue;
                }

                if (sc.IsStripCycle)
                {
                    string stripDisp = ConfigService.ResolveDisplay(ConfigService.Current.activeStripScreen ?? "right");
                    int stripNum = ConfigService.GetFriendlyScreenNumber(stripDisp);
                    string sigStrip = "STRIP|" + stripNum + "|" + (sc.CustomAccentHex ?? "") + "|" + ConfigService.Current.keySafeInset;
                    if (sigStrip != sc.LastRenderSignature)
                    {
                        sc.LastRenderSignature = sigStrip;
                        await Program.SendImageAsync(sc.ContextId, KeyRenderer.RenderStripCycleDataUri(stripNum, sc.CustomAccentHex), ct);
                    }
                    continue;
                }

                if (sc.IsKeyboardLang)
                {
                    string langCode = "EN";
                    string nativeName = "English";
                    string cultureName = "en-US";
                    try
                    {
                        uint pid;
                        uint tid = (fg != IntPtr.Zero && Win32Native.IsWindow(fg)) ? Win32Native.GetWindowThreadProcessId(fg, out pid) : 0;
                        IntPtr hkl = Win32Native.GetKeyboardLayout(tid);
                        int langId = hkl.ToInt32() & 0xFFFF;
                        if (langId != 0)
                        {
                            var ci = new CultureInfo(langId);
                            langCode = ci.TwoLetterISOLanguageName.ToUpperInvariant();
                            nativeName = ci.NativeName;
                            int parenIdx = nativeName.IndexOf('(');
                            if (parenIdx > 0) nativeName = nativeName.Substring(0, parenIdx).Trim();
                            cultureName = ci.Name;
                        }
                    }
                    catch { }

                    string kbSig = "KBLANG|" + langCode + "|" + cultureName + "|" + (sc.CustomAccentHex ?? "");
                    if (kbSig != sc.LastRenderSignature)
                    {
                        sc.LastRenderSignature = kbSig;
                        await Program.SendImageAsync(sc.ContextId, KeyRenderer.RenderKeyboardLangDataUri(langCode, nativeName, cultureName, sc.CustomAccentHex), ct);
                    }
                    continue;
                }

                if (sc.IsMaximizeToggle)
                {
                    bool fgMax = (fg != IntPtr.Zero && Win32Native.IsWindow(fg) && Win32Native.IsZoomed(fg));
                    string maxSig = fgMax ? "MAX_ON" : "MAX_OFF";
                    if (maxSig != sc.LastRenderSignature)
                    {
                        sc.LastRenderSignature = maxSig;
                        await Program.SendImageAsync(sc.ContextId, KeyRenderer.RenderMaximizeToggleDataUri(fgMax), ct);
                    }
                    continue;
                }

                if (!string.IsNullOrEmpty(sc.ThrowFromRef) && !string.IsNullOrEmpty(sc.ThrowToRef))
                {
                    string fgDisp = (fg != IntPtr.Zero && Win32Native.IsWindow(fg))
                        ? WindowManager.GetWindowDisplayDevice(fg, Win32Native.IsIconic(fg))
                        : "";
                    string toDisp = ConfigService.ResolveDisplay(sc.ThrowToRef);
                    string fromDisp = ConfigService.ResolveDisplay(sc.ThrowFromRef);
                    bool fgOnTo = string.Equals(fgDisp, toDisp, StringComparison.OrdinalIgnoreCase);
                    int fromNum = ConfigService.GetFriendlyScreenNumber(fromDisp);
                    int toNum = ConfigService.GetFriendlyScreenNumber(toDisp);
                    string throwSig = "PAIR|" + fromNum + "|" + toNum + "|" + (fgOnTo ? "T" : "F") + "|" + (sc.CustomAccentHex ?? "");
                    if (throwSig != sc.LastRenderSignature)
                    {
                        sc.LastRenderSignature = throwSig;
                        await Program.SendImageAsync(sc.ContextId, KeyRenderer.RenderThrowPairDataUri(fromNum, toNum, fgOnTo, sc.CustomAccentHex), ct);
                    }
                    continue;
                }

                if (!string.IsNullOrEmpty(sc.ThrowMode))
                {
                    string fgDisp = (fg != IntPtr.Zero && Win32Native.IsWindow(fg))
                        ? WindowManager.GetWindowDisplayDevice(fg, Win32Native.IsIconic(fg))
                        : "";
                    bool fgOnRight = string.Equals(fgDisp, ConfigService.ResolveDisplay("right"), StringComparison.OrdinalIgnoreCase);
                    string throwSig = sc.ThrowMode + "|" + (fgOnRight ? "R" : "O");
                    if (throwSig != sc.LastRenderSignature)
                    {
                        sc.LastRenderSignature = throwSig;
                        await Program.SendImageAsync(sc.ContextId, KeyRenderer.RenderThrowButtonDataUri(sc.ThrowMode, fgOnRight), ct);
                    }
                    continue;
                }

                string effectiveScreenKey = sc.ScreenKey == "dynamic_strip" ? (ConfigService.Current.activeStripScreen ?? "right") : sc.ScreenKey;
                string resolvedDisp = ConfigService.ResolveDisplay(effectiveScreenKey);
                var map = assignedByDisplay.ContainsKey(resolvedDisp) ? assignedByDisplay[resolvedDisp] : new Dictionary<string, WindowInfo>();
                string key = (sc.IsStable ? "S" : "R") + sc.SlotIndex;
                WindowInfo win = map.ContainsKey(key) ? map[key] : null;
                int screenNum = ConfigService.GetFriendlyScreenNumber(resolvedDisp);

                sc.AssignedHwnd = win != null ? win.Hwnd : IntPtr.Zero;

                string sig = win == null
                    ? "EMPTY|" + screenNum + "|" + key + "|" + (sc.CustomAccentHex ?? "")
                    : string.Format("{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}",
                        win.Hwnd.ToInt64(),
                        win.AppBadge,
                        win.PrimaryLine,
                        win.SecondaryLine,
                        win.IsFocused ? "F" : "N",
                        win.IsTopVisibleOnDisplay ? "T" : "B",
                        win.IsMinimized ? "M" : "O",
                        screenNum,
                        sc.CustomAccentHex ?? "");

                if (sig != sc.LastRenderSignature)
                {
                    sc.LastRenderSignature = sig;
                    await Program.SendImageAsync(sc.ContextId, KeyRenderer.RenderKeyImageDataUri(sc, win, screenNum), ct);
                }
            }
        }

        private static Dictionary<string, WindowInfo> AssignScreenSlots(string displayDevice, int stableCount, int recentCount, List<WindowInfo> allWindows)
        {
            var result = new Dictionary<string, WindowInfo>();
            var onScreen = allWindows
                .Where(w => string.Equals(w.DisplayDevice, displayDevice, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var byHwnd = onScreen.ToDictionary(w => w.Hwnd, w => w);

            if (!StableSlotsByDisplay.ContainsKey(displayDevice))
            {
                StableSlotsByDisplay[displayDevice] = new List<IntPtr>();
            }
            var stable = StableSlotsByDisplay[displayDevice];
            while (stable.Count < stableCount) stable.Add(IntPtr.Zero);

            var usedStable = new HashSet<IntPtr>();
            for (int i = 0; i < stableCount; i++)
            {
                if (stable[i] != IntPtr.Zero && byHwnd.ContainsKey(stable[i]))
                {
                    usedStable.Add(stable[i]);
                }
                else
                {
                    stable[i] = IntPtr.Zero;
                }
            }

            var candidatesForStable = onScreen
                .Where(w => !usedStable.Contains(w.Hwnd))
                .OrderBy(w => w.IsMinimized ? 1 : 0)
                .ThenBy(w => w.ZIndex)
                .ToList();

            int candIdx = 0;
            for (int i = 0; i < stableCount; i++)
            {
                if (stable[i] == IntPtr.Zero && candIdx < candidatesForStable.Count)
                {
                    stable[i] = candidatesForStable[candIdx].Hwnd;
                    usedStable.Add(stable[i]);
                    candIdx++;
                }

                if (stable[i] != IntPtr.Zero && byHwnd.ContainsKey(stable[i]))
                {
                    result["S" + i] = byHwnd[stable[i]];
                }
            }

            if (recentCount > 0)
            {
                var recentCandidates = onScreen
                    .Where(w => !usedStable.Contains(w.Hwnd))
                    .OrderByDescending(w => LastActiveTicks.ContainsKey(w.Hwnd) ? LastActiveTicks[w.Hwnd] : 0)
                    .ThenBy(w => w.ZIndex)
                    .Take(recentCount)
                    .ToList();

                for (int i = 0; i < recentCandidates.Count; i++)
                {
                    result["R" + i] = recentCandidates[i];
                }
            }

            return result;
        }
    }
}
