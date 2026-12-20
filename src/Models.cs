using System;
using System.Collections.Generic;

namespace ScreenDock
{
    public class DockConfig
    {
        public string leftDisplay = "auto";
        public string middleDisplay = "auto";
        public string rightDisplay = "auto";
        public string activeStripScreen = "right"; // dynamic strip monitor: left | mid | right | auto:N | \\.\DISPLAYx
        public int pollIntervalMs = 300;
        public int longPressMinimizeMs = 550;
        public int doubleTapWindowMs = 400;
        public bool showMinimized = true;
        public bool enableDashboard = true;
        public int dashboardPort = 29055;
        public string language = "ar";
        public string cssPreset = "obsidian";
        public string customCss = "";
        public string styleProfileId = "window-mentor";
        public string leftAccentHex = "#22D3EE";
        public string midAccentHex = "#3B82F6";
        public string rightAccentHex = "#FBBF24";
        public string keyboardArabicHex = "#E11D48";
        public string keyboardOtherHex = "#22D3EE";
        public string keyBgHex = "#11151E";
        public string keyFocusBgHex = "#182235";
        public string textHex = "#F5F8FC";
        public string secondaryTextHex = "#A0B4CD";
        public int keyRadius = 14;
        public int keyBorderWidth = 4;
        public int keySafeInset = 8;
        public string keyBorderStyle = "full"; // full | top_bar | bottom_bar | left_bar | focus_only | double_ring | none
        public string keyBgStyle = "gradient"; // solid | gradient | tinted | radial_glow
        public int headerAlpha = 34; // 0..100
        public bool focusGlow = true;
        public string keyLayout = "standard"; // standard | icon_focus | compact | split_badge
        public string keyFontFamily = "Segoe UI";
        public int keyFontScale = 100; // 75..135
        public string keyTextAlign = "start"; // start | center
        public int iconSize = 22; // 16..48
        public bool uppercaseBadge = false;
        public int minimizedOpacity = 45; // 20..85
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
        public bool IsCloseWindow;
        public bool IsMinimizeWindow;
        public bool IsStripCycle;
        public bool IsPeekMode; // true = 1x front, 2x send behind unfocused, hold minimize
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
