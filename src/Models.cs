using System;
using System.Collections.Generic;

namespace ScreenDock
{
    public class DockConfig
    {
        public string leftDisplay = "auto";
        public string middleDisplay = "auto";
        public string rightDisplay = "auto";
        public int pollIntervalMs = 300;
        public int longPressMinimizeMs = 550;
        public int doubleTapWindowMs = 400;
        public bool showMinimized = true;
        public bool enableDashboard = true;
        public int dashboardPort = 29055;
        public string language = "ar";
        public string cssPreset = "obsidian";
        public string customCss = "";
        public string leftAccentHex = "#22D3EE";
        public string midAccentHex = "#60A5FA";
        public string rightAccentHex = "#FBBF24";
        public string keyBgHex = "#14171D";
        public string keyFocusBgHex = "#1A2434";
        public int keyRadius = 14;
        public int keyBorderWidth = 5;
        public int keySafeInset = 8;
        public string keyBorderStyle = "full"; // full | top_bar | bottom_bar | focus_only | none
        public string keyBgStyle = "solid"; // solid | gradient | tinted
        public string keyLayout = "standard"; // standard | icon_focus | compact
        public string keyFontFamily = "Segoe UI";
        public int keyFontScale = 100; // 80..130
        public string keyTextAlign = "start"; // start | center
        public int minimizedOpacity = 45; // 25..80
        public bool showAppIcon = true;
        public bool showAppBadge = true;
        public bool showSecondaryLine = true;
        public bool showSlotTag = false;
        public bool showFocusDot = true;
        public bool showFooterScreen = true;
        public List<string> hiddenProcesses = new List<string> { "1Password", "1Password-BrowserSupport", "StreamDeck" };
        public List<string> hiddenTitleKeywords = new List<string> { "1Password" };
    }

    public class MonitorSnapshot
    {
        public string deviceName;
        public int left;
        public int top;
        public int width;
        public int height;
        public bool isPrimary;
    }

    public class WindowInfo
    {
        public IntPtr Hwnd;
        public string RawTitle;
        public string ProcessName;
        public string ExePath;
        public string DisplayDevice;
        public bool IsMinimized;
        public bool IsFocused;
        public bool IsTopVisibleOnDisplay;
        public int ZIndex;
        public string AppBadge;
        public string PrimaryLine;
        public string SecondaryLine;
    }

    public class SlotContext
    {
        public string ContextId;
        public string ActionUuid;
        public bool IsMaximizeToggle;
        public bool IsKeyboardLang;
        public string ThrowMode; // legacy: "mid_right", "left_right"
        public string ThrowFromRef; // any screen ref: "left", "mid", "right", "auto:0", or \\.\DISPLAYx
        public string ThrowToRef;   // any screen ref
        public string ScreenKey; // "left", "mid", "right", "auto:N", or \\.\DISPLAYx
        public bool IsStable;
        public int SlotIndex; // 0..N (unlimited)
        public string CustomAccentHex; // optional per-key accent color override
        public IntPtr AssignedHwnd;
        public string LastRenderSignature;
        public DateTime KeyDownUtc;
        public DateTime LastTapUtc;
        public IntPtr LastTapHwnd;
    }
}
