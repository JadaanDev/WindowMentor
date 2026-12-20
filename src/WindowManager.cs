using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace ScreenDock
{
    internal static class WindowManager
    {
        internal static List<MonitorSnapshot> GetConnectedMonitorsSorted()
        {
            var list = new List<MonitorSnapshot>();
            Win32Native.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr hMon, IntPtr hdc, ref Win32Native.RECT lprc, IntPtr data) =>
            {
                var mi = new Win32Native.MONITORINFOEX();
                mi.cbSize = Marshal.SizeOf(typeof(Win32Native.MONITORINFOEX));
                if (Win32Native.GetMonitorInfo(hMon, ref mi))
                {
                    list.Add(new MonitorSnapshot
                    {
                        deviceName = mi.szDevice,
                        left = mi.rcMonitor.Left,
                        top = mi.rcMonitor.Top,
                        width = mi.rcMonitor.Right - mi.rcMonitor.Left,
                        height = mi.rcMonitor.Bottom - mi.rcMonitor.Top,
                        isPrimary = (mi.dwFlags & 1) != 0
                    });
                }
                return true;
            }, IntPtr.Zero);

            return list.OrderBy(m => m.left).ThenBy(m => m.top).ToList();
        }

        internal static bool TryGetMonitorWorkArea(string deviceName, out Win32Native.RECT workArea)
        {
            Win32Native.RECT found = new Win32Native.RECT();
            bool matched = false;
            Win32Native.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr hMon, IntPtr hdc, ref Win32Native.RECT lprc, IntPtr data) =>
            {
                var mi = new Win32Native.MONITORINFOEX();
                mi.cbSize = Marshal.SizeOf(typeof(Win32Native.MONITORINFOEX));
                if (Win32Native.GetMonitorInfo(hMon, ref mi) && string.Equals(mi.szDevice, deviceName, StringComparison.OrdinalIgnoreCase))
                {
                    found = mi.rcWork;
                    matched = true;
                    return false;
                }
                return true;
            }, IntPtr.Zero);
            workArea = found;
            return matched;
        }

        internal static void FocusWindow(IntPtr hWnd)
        {
            try
            {
                if (Win32Native.IsIconic(hWnd))
                {
                    Win32Native.ShowWindow(hWnd, Win32Native.SW_RESTORE);
                }

                IntPtr fg = Win32Native.GetForegroundWindow();
                uint fgPid;
                uint fgThread = fg != IntPtr.Zero ? Win32Native.GetWindowThreadProcessId(fg, out fgPid) : 0;
                uint targetPid;
                uint targetThread = Win32Native.GetWindowThreadProcessId(hWnd, out targetPid);
                uint currentThread = Win32Native.GetCurrentThreadId();

                if (fgThread != 0 && fgThread != currentThread) Win32Native.AttachThreadInput(currentThread, fgThread, true);
                if (targetThread != 0 && targetThread != currentThread) Win32Native.AttachThreadInput(currentThread, targetThread, true);

                Win32Native.BringWindowToTop(hWnd);
                Win32Native.SetForegroundWindow(hWnd);

                if (targetThread != 0 && targetThread != currentThread) Win32Native.AttachThreadInput(currentThread, targetThread, false);
                if (fgThread != 0 && fgThread != currentThread) Win32Native.AttachThreadInput(currentThread, fgThread, false);

                SlotAssigner.RecordActivity(hWnd);
            }
            catch (Exception ex)
            {
                Program.Log("FocusWindow error: " + ex.Message);
            }
        }

        internal static void ToggleMaximizeFocusedWindow()
        {
            try
            {
                IntPtr fg = Win32Native.GetForegroundWindow();
                if (fg == IntPtr.Zero || !Win32Native.IsWindow(fg)) return;
                Win32Native.ShowWindow(fg, Win32Native.IsZoomed(fg) ? Win32Native.SW_RESTORE : Win32Native.SW_MAXIMIZE);
            }
            catch (Exception ex)
            {
                Program.Log("ToggleMaximize error: " + ex.Message);
            }
        }

        internal static void CloseFocusedWindow()
        {
            try
            {
                IntPtr fg = Win32Native.GetForegroundWindow();
                if (fg == IntPtr.Zero || !Win32Native.IsWindow(fg)) return;
                Win32Native.PostMessage(fg, Win32Native.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
            }
            catch (Exception ex)
            {
                Program.Log("CloseFocusedWindow error: " + ex.Message);
            }
        }

        internal static void MinimizeFocusedWindow()
        {
            try
            {
                IntPtr fg = Win32Native.GetForegroundWindow();
                if (fg == IntPtr.Zero || !Win32Native.IsWindow(fg)) return;
                Win32Native.ShowWindow(fg, Win32Native.SW_MINIMIZE);
            }
            catch (Exception ex)
            {
                Program.Log("MinimizeFocusedWindow error: " + ex.Message);
            }
        }

        internal static void SendWindowBehindUnfocused(IntPtr hWnd)
        {
            try
            {
                if (hWnd == IntPtr.Zero || !Win32Native.IsWindow(hWnd)) return;
                Win32Native.SetWindowPos(
                    hWnd,
                    Win32Native.HWND_BOTTOM,
                    0, 0, 0, 0,
                    Win32Native.SWP_NOMOVE | Win32Native.SWP_NOSIZE | Win32Native.SWP_NOACTIVATE);
            }
            catch (Exception ex)
            {
                Program.Log("SendWindowBehindUnfocused error: " + ex.Message);
            }
        }

        internal static void CycleStripScreen()
        {
            try
            {
                string cur = (ConfigService.Current.activeStripScreen ?? "right").ToLowerInvariant();
                string next = cur == "right" ? "left" : (cur == "left" ? "mid" : "right");
                ConfigService.Current.activeStripScreen = next;
                ConfigService.Save(ConfigService.Current);
                ConfigService.ForceRefreshAll = true;
            }
            catch (Exception ex)
            {
                Program.Log("CycleStripScreen error: " + ex.Message);
            }
        }

        internal static void HandleThrowPair(string fromRef, string toRef)
        {
            try
            {
                IntPtr fg = Win32Native.GetForegroundWindow();
                if (fg == IntPtr.Zero || !Win32Native.IsWindow(fg)) return;
                string fromDisp = ConfigService.ResolveDisplay(fromRef);
                string toDisp = ConfigService.ResolveDisplay(toRef);
                string curDisp = GetWindowDisplayDevice(fg, Win32Native.IsIconic(fg));
                bool isOnTo = string.Equals(curDisp, toDisp, StringComparison.OrdinalIgnoreCase);
                MoveWindowToDisplay(fg, isOnTo ? fromDisp : toDisp);
            }
            catch (Exception ex)
            {
                Program.Log("HandleThrowPair error: " + ex.Message);
            }
        }

        internal static void HandleThrowAction(string throwMode)
        {
            if (throwMode == "mid_right") HandleThrowPair("mid", "right");
            else if (throwMode == "left_right") HandleThrowPair("left", "right");
            else HandleThrowPair("left", "mid");
        }

        internal static void MoveWindowToOppositeScreen(IntPtr hWnd, string currentScreenKey)
        {
            string curDisp = ConfigService.ResolveDisplay(currentScreenKey);
            string leftDisp = ConfigService.ResolveDisplay("left");
            string midDisp = ConfigService.ResolveDisplay("mid");
            string dstDisplay = string.Equals(curDisp, leftDisp, StringComparison.OrdinalIgnoreCase) ? midDisp : leftDisp;
            MoveWindowToDisplay(hWnd, dstDisplay);
        }

        internal static void MoveWindowToDisplay(IntPtr hWnd, string dstDisplay)
        {
            try
            {
                bool isMin = Win32Native.IsIconic(hWnd);
                string srcDisplay = GetWindowDisplayDevice(hWnd, isMin);
                if (string.IsNullOrEmpty(srcDisplay) || string.Equals(srcDisplay, dstDisplay, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                Win32Native.RECT srcWork, dstWork;
                if (!TryGetMonitorWorkArea(srcDisplay, out srcWork) || !TryGetMonitorWorkArea(dstDisplay, out dstWork))
                {
                    return;
                }

                bool wasMaximized = Win32Native.IsZoomed(hWnd);
                if (isMin || wasMaximized)
                {
                    Win32Native.ShowWindow(hWnd, Win32Native.SW_RESTORE);
                }

                Win32Native.RECT wr;
                if (!Win32Native.GetWindowRect(hWnd, out wr)) return;

                int w = Math.Max(200, wr.Right - wr.Left);
                int h = Math.Max(150, wr.Bottom - wr.Top);

                int dstW = dstWork.Right - dstWork.Left;
                int dstH = dstWork.Bottom - dstWork.Top;
                if (w > dstW) w = dstW;
                if (h > dstH) h = dstH;

                int relX = wr.Left - srcWork.Left;
                int relY = wr.Top - srcWork.Top;

                int newX = dstWork.Left + relX;
                int newY = dstWork.Top + relY;

                if (newX < dstWork.Left) newX = dstWork.Left;
                if (newY < dstWork.Top) newY = dstWork.Top;
                if (newX + w > dstWork.Right) newX = Math.Max(dstWork.Left, dstWork.Right - w);
                if (newY + h > dstWork.Bottom) newY = Math.Max(dstWork.Top, dstWork.Bottom - h);

                Win32Native.SetWindowPos(hWnd, IntPtr.Zero, newX, newY, w, h, Win32Native.SWP_NOZORDER | Win32Native.SWP_SHOWWINDOW);

                if (wasMaximized)
                {
                    Win32Native.ShowWindow(hWnd, Win32Native.SW_MAXIMIZE);
                }

                FocusWindow(hWnd);
            }
            catch (Exception ex)
            {
                Program.Log("MoveWindowToDisplay error: " + ex.Message);
            }
        }

        internal static List<WindowInfo> EnumerateCandidateWindows(IntPtr fgHwnd)
        {
            var list = new List<WindowInfo>();
            var topVisibleSeenPerDisplay = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int z = 0;

            Win32Native.EnumWindows((hWnd, lParam) =>
            {
                if (!Win32Native.IsWindowVisible(hWnd)) return true;

                bool isMin = Win32Native.IsIconic(hWnd);
                if (isMin && !ConfigService.Current.showMinimized) return true;

                if (Win32Native.GetWindowTextLength(hWnd) <= 0) return true;

                string cls = GetClass(hWnd);
                if (Win32Native.ExcludedClasses.Contains(cls)) return true;

                long exStyle = Win32Native.GetWindowLongPtr64(hWnd, Win32Native.GWL_EXSTYLE).ToInt64();
                bool isAppWindow = (exStyle & Win32Native.WS_EX_APPWINDOW) != 0;
                bool isToolWindow = (exStyle & Win32Native.WS_EX_TOOLWINDOW) != 0;
                bool isNoActivate = (exStyle & Win32Native.WS_EX_NOACTIVATE) != 0;

                if (isNoActivate) return true;
                if (isToolWindow && !isAppWindow) return true;
                if (Win32Native.GetWindow(hWnd, Win32Native.GW_OWNER) != IntPtr.Zero && !isAppWindow) return true;
                if (IsCloaked(hWnd)) return true;

                string rawTitle = GetTitle(hWnd);
                if (string.IsNullOrWhiteSpace(rawTitle)) return true;

                string exePath = GetProcessPath(hWnd);
                string procName = string.IsNullOrEmpty(exePath) ? "" : Path.GetFileNameWithoutExtension(exePath);

                if (TitleParser.IsBlockedByPrivacy(procName, rawTitle)) return true;

                string display = GetWindowDisplayDevice(hWnd, isMin);
                if (string.IsNullOrEmpty(display)) return true;

                bool isTopOnDisplay = false;
                if (!isMin && !topVisibleSeenPerDisplay.Contains(display))
                {
                    topVisibleSeenPerDisplay.Add(display);
                    isTopOnDisplay = true;
                }

                string badge, primary, secondary;
                TitleParser.ParseFriendlyTitle(procName, rawTitle, out badge, out primary, out secondary);

                list.Add(new WindowInfo
                {
                    Hwnd = hWnd,
                    RawTitle = rawTitle,
                    ProcessName = procName,
                    ExePath = exePath,
                    DisplayDevice = display,
                    IsMinimized = isMin,
                    IsFocused = (hWnd == fgHwnd),
                    IsTopVisibleOnDisplay = isTopOnDisplay,
                    ZIndex = z++,
                    AppBadge = badge,
                    PrimaryLine = primary,
                    SecondaryLine = secondary
                });

                return true;
            }, IntPtr.Zero);

            return list;
        }

        internal static string GetWindowDisplayDevice(IntPtr hWnd, bool isMinimized)
        {
            IntPtr hMon = IntPtr.Zero;
            if (isMinimized)
            {
                var wp = new Win32Native.WINDOWPLACEMENT();
                wp.length = Marshal.SizeOf(typeof(Win32Native.WINDOWPLACEMENT));
                if (Win32Native.GetWindowPlacement(hWnd, ref wp))
                {
                    Win32Native.RECT r = wp.rcNormalPosition;
                    hMon = Win32Native.MonitorFromRect(ref r, Win32Native.MONITOR_DEFAULTTONEAREST);
                }
            }
            if (hMon == IntPtr.Zero)
            {
                hMon = Win32Native.MonitorFromWindow(hWnd, Win32Native.MONITOR_DEFAULTTONEAREST);
            }
            if (hMon == IntPtr.Zero) return null;

            var mi = new Win32Native.MONITORINFOEX();
            mi.cbSize = Marshal.SizeOf(typeof(Win32Native.MONITORINFOEX));
            return Win32Native.GetMonitorInfo(hMon, ref mi) ? mi.szDevice : null;
        }

        private static bool IsCloaked(IntPtr hWnd)
        {
            int cloaked = 0;
            int hr = Win32Native.DwmGetWindowAttribute(hWnd, Win32Native.DWMWA_CLOAKED, out cloaked, Marshal.SizeOf(typeof(int)));
            return hr == 0 && cloaked != 0;
        }

        private static string GetTitle(IntPtr hWnd)
        {
            int len = Win32Native.GetWindowTextLength(hWnd);
            if (len <= 0) return string.Empty;
            var sb = new StringBuilder(len + 1);
            Win32Native.GetWindowText(hWnd, sb, sb.Capacity);
            return sb.ToString();
        }

        private static string GetClass(IntPtr hWnd)
        {
            var sb = new StringBuilder(256);
            Win32Native.GetClassName(hWnd, sb, sb.Capacity);
            return sb.ToString();
        }

        private static string GetProcessPath(IntPtr hWnd)
        {
            uint pid;
            Win32Native.GetWindowThreadProcessId(hWnd, out pid);
            if (pid == 0) return "";
            IntPtr hProc = Win32Native.OpenProcess(Win32Native.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (hProc == IntPtr.Zero) return "";
            try
            {
                var sb = new StringBuilder(1024);
                int cap = sb.Capacity;
                return Win32Native.QueryFullProcessImageName(hProc, 0, sb, ref cap) ? sb.ToString() : "";
            }
            finally
            {
                Win32Native.CloseHandle(hProc);
            }
        }
    }
}
