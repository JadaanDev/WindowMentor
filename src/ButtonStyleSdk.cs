using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace ScreenDock
{
    public class ButtonStyleProfile
    {
        public int schemaVersion = 1;
        public string id = "window-mentor";
        public string name = "Window Mentor Signature";
        public string author = "Window Mentor";
        public bool isBuiltin = false;

        // Screen & action accents
        public string leftAccentHex = "#22D3EE";
        public string midAccentHex = "#3B82F6";
        public string rightAccentHex = "#FBBF24";
        public string keyboardArabicHex = "#E11D48";
        public string keyboardOtherHex = "#22D3EE";

        // Surfaces & text
        public string keyBgHex = "#11151E";
        public string keyFocusBgHex = "#182235";
        public string textHex = "#F5F8FC";
        public string secondaryTextHex = "#A0B4CD";
        public string keyBgStyle = "gradient"; // solid | gradient | tinted | radial_glow
        public int headerAlpha = 34; // 0..100
        public int minimizedOpacity = 45; // 20..85

        // Geometry & anti-clipping
        public int keySafeInset = 8; // 0..16
        public int keyRadius = 14; // 0..32
        public int keyBorderWidth = 4; // 1..10
        public string keyBorderStyle = "full"; // full | top_bar | bottom_bar | left_bar | focus_only | double_ring | none
        public bool focusGlow = true;

        // Layout & typography
        public string keyLayout = "standard"; // standard | icon_focus | compact | split_badge
        public string keyFontFamily = "Segoe UI";
        public int keyFontScale = 100; // 75..135
        public string keyTextAlign = "start"; // start | center
        public int iconSize = 22; // 16..48
        public bool uppercaseBadge = false;

        // Element visibility
        public bool showAppIcon = true;
        public bool showAppBadge = true;
        public bool showSecondaryLine = true;
        public bool showSlotTag = false;
        public bool showFocusDot = true;
        public bool showFooterScreen = true;
    }

    internal static class ButtonStyleSdk
    {
        internal const int SchemaVersion = 1;
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 4 * 1024 * 1024 };

        internal static string StylesDir
        {
            get { return Path.Combine(Program.BaseDir ?? AppDomain.CurrentDomain.BaseDirectory, "styles"); }
        }

        internal static List<ButtonStyleProfile> GetBuiltinProfiles()
        {
            return new List<ButtonStyleProfile>
            {
                new ButtonStyleProfile
                {
                    id = "window-mentor",
                    name = "Window Mentor Signature",
                    author = "Window Mentor",
                    isBuiltin = true,
                    leftAccentHex = "#22D3EE",
                    midAccentHex = "#3B82F6",
                    rightAccentHex = "#FBBF24",
                    keyboardArabicHex = "#E11D48",
                    keyboardOtherHex = "#22D3EE",
                    keyBgHex = "#11151E",
                    keyFocusBgHex = "#182235",
                    keyBgStyle = "gradient",
                    keySafeInset = 8,
                    keyRadius = 14,
                    keyBorderWidth = 4,
                    keyBorderStyle = "full",
                    keyLayout = "standard",
                    focusGlow = true,
                    showAppIcon = true,
                    showAppBadge = true,
                    showSecondaryLine = true,
                    showSlotTag = false,
                    showFocusDot = true,
                    showFooterScreen = true
                },
                new ButtonStyleProfile
                {
                    id = "icon-focus",
                    name = "Icon Focus",
                    author = "Window Mentor",
                    isBuiltin = true,
                    keyBgHex = "#0D1118",
                    keyFocusBgHex = "#162033",
                    keyBgStyle = "tinted",
                    keySafeInset = 8,
                    keyRadius = 16,
                    keyBorderWidth = 4,
                    keyBorderStyle = "focus_only",
                    keyLayout = "icon_focus",
                    keyTextAlign = "center",
                    iconSize = 42,
                    showAppIcon = true,
                    showAppBadge = false,
                    showSecondaryLine = false,
                    showSlotTag = true,
                    showFocusDot = true,
                    showFooterScreen = false
                },
                new ButtonStyleProfile
                {
                    id = "compact-pro",
                    name = "Compact Pro",
                    author = "Window Mentor",
                    isBuiltin = true,
                    keyBgHex = "#10141D",
                    keyFocusBgHex = "#1A2438",
                    keyBgStyle = "solid",
                    keySafeInset = 7,
                    keyRadius = 12,
                    keyBorderWidth = 4,
                    keyBorderStyle = "top_bar",
                    keyLayout = "compact",
                    keyFontScale = 108,
                    showAppIcon = false,
                    showAppBadge = false,
                    showSecondaryLine = true,
                    showSlotTag = true,
                    showFocusDot = true,
                    showFooterScreen = true
                },
                new ButtonStyleProfile
                {
                    id = "neon-studio",
                    name = "Neon Studio",
                    author = "Window Mentor",
                    isBuiltin = true,
                    leftAccentHex = "#00F0FF",
                    midAccentHex = "#60A5FA",
                    rightAccentHex = "#F43F5E",
                    keyboardArabicHex = "#F43F5E",
                    keyboardOtherHex = "#00F0FF",
                    keyBgHex = "#090B10",
                    keyFocusBgHex = "#10192A",
                    keyBgStyle = "radial_glow",
                    keySafeInset = 9,
                    keyRadius = 16,
                    keyBorderWidth = 4,
                    keyBorderStyle = "double_ring",
                    keyLayout = "split_badge",
                    uppercaseBadge = true,
                    focusGlow = true,
                    showAppIcon = true,
                    showAppBadge = true,
                    showSecondaryLine = true,
                    showSlotTag = true,
                    showFocusDot = true,
                    showFooterScreen = true
                },
                new ButtonStyleProfile
                {
                    id = "ultra-minimal",
                    name = "Ultra Minimal",
                    author = "Window Mentor",
                    isBuiltin = true,
                    keyBgHex = "#0D1017",
                    keyFocusBgHex = "#141B29",
                    keyBgStyle = "solid",
                    keySafeInset = 10,
                    keyRadius = 18,
                    keyBorderWidth = 3,
                    keyBorderStyle = "bottom_bar",
                    keyLayout = "standard",
                    keyFontScale = 95,
                    headerAlpha = 16,
                    focusGlow = false,
                    showAppIcon = true,
                    showAppBadge = true,
                    showSecondaryLine = false,
                    showSlotTag = false,
                    showFocusDot = true,
                    showFooterScreen = false
                }
            };
        }

        internal static List<ButtonStyleProfile> GetAllProfiles()
        {
            var list = GetBuiltinProfiles();
            try
            {
                if (Directory.Exists(StylesDir))
                {
                    foreach (string file in Directory.GetFiles(StylesDir, "*.json"))
                    {
                        try
                        {
                            var p = Json.Deserialize<ButtonStyleProfile>(File.ReadAllText(file));
                            if (p != null)
                            {
                                p.isBuiltin = false;
                                if (string.IsNullOrWhiteSpace(p.id)) p.id = Path.GetFileNameWithoutExtension(file);
                                Normalize(p);
                                list.RemoveAll(x => string.Equals(x.id, p.id, StringComparison.OrdinalIgnoreCase) && !x.isBuiltin);
                                list.Add(p);
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
            return list;
        }

        internal static ButtonStyleProfile SaveUserProfile(ButtonStyleProfile profile)
        {
            if (profile == null) throw new ArgumentNullException("profile");
            Normalize(profile);
            string safeId = SanitizeId(profile.id);
            if (string.IsNullOrEmpty(safeId)) safeId = SanitizeId(profile.name);
            if (string.IsNullOrEmpty(safeId)) safeId = "custom-" + DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            profile.id = safeId;
            profile.isBuiltin = false;
            profile.schemaVersion = SchemaVersion;

            Directory.CreateDirectory(StylesDir);
            string path = Path.Combine(StylesDir, safeId + ".json");
            File.WriteAllText(path, Json.Serialize(profile));
            return profile;
        }

        internal static bool DeleteUserProfile(string id)
        {
            string safeId = SanitizeId(id);
            if (string.IsNullOrEmpty(safeId)) return false;
            string path = Path.Combine(StylesDir, safeId + ".json");
            if (File.Exists(path))
            {
                File.Delete(path);
                return true;
            }
            return false;
        }

        internal static ButtonStyleProfile FromConfig(DockConfig cfg)
        {
            var p = new ButtonStyleProfile
            {
                id = string.IsNullOrWhiteSpace(cfg.styleProfileId) ? "window-mentor" : cfg.styleProfileId,
                leftAccentHex = cfg.leftAccentHex,
                midAccentHex = cfg.midAccentHex,
                rightAccentHex = cfg.rightAccentHex,
                keyboardArabicHex = cfg.keyboardArabicHex,
                keyboardOtherHex = cfg.keyboardOtherHex,
                keyBgHex = cfg.keyBgHex,
                keyFocusBgHex = cfg.keyFocusBgHex,
                textHex = cfg.textHex,
                secondaryTextHex = cfg.secondaryTextHex,
                keyBgStyle = cfg.keyBgStyle,
                headerAlpha = cfg.headerAlpha,
                minimizedOpacity = cfg.minimizedOpacity,
                keySafeInset = cfg.keySafeInset,
                keyRadius = cfg.keyRadius,
                keyBorderWidth = cfg.keyBorderWidth,
                keyBorderStyle = cfg.keyBorderStyle,
                focusGlow = cfg.focusGlow,
                keyLayout = cfg.keyLayout,
                keyFontFamily = cfg.keyFontFamily,
                keyFontScale = cfg.keyFontScale,
                keyTextAlign = cfg.keyTextAlign,
                iconSize = cfg.iconSize,
                uppercaseBadge = cfg.uppercaseBadge,
                showAppIcon = cfg.showAppIcon,
                showAppBadge = cfg.showAppBadge,
                showSecondaryLine = cfg.showSecondaryLine,
                showSlotTag = cfg.showSlotTag,
                showFocusDot = cfg.showFocusDot,
                showFooterScreen = cfg.showFooterScreen
            };
            Normalize(p);
            return p;
        }

        internal static void Normalize(ButtonStyleProfile p)
        {
            if (p == null) return;
            p.schemaVersion = SchemaVersion;
            if (string.IsNullOrWhiteSpace(p.name)) p.name = p.id ?? "Custom Style";
            if (string.IsNullOrWhiteSpace(p.author)) p.author = "Custom";
            if (string.IsNullOrWhiteSpace(p.leftAccentHex)) p.leftAccentHex = "#22D3EE";
            if (string.IsNullOrWhiteSpace(p.midAccentHex)) p.midAccentHex = "#3B82F6";
            if (string.IsNullOrWhiteSpace(p.rightAccentHex)) p.rightAccentHex = "#FBBF24";
            if (string.IsNullOrWhiteSpace(p.keyboardArabicHex)) p.keyboardArabicHex = "#E11D48";
            if (string.IsNullOrWhiteSpace(p.keyboardOtherHex)) p.keyboardOtherHex = "#22D3EE";
            if (string.IsNullOrWhiteSpace(p.keyBgHex)) p.keyBgHex = "#11151E";
            if (string.IsNullOrWhiteSpace(p.keyFocusBgHex)) p.keyFocusBgHex = "#182235";
            if (string.IsNullOrWhiteSpace(p.textHex)) p.textHex = "#F5F8FC";
            if (string.IsNullOrWhiteSpace(p.secondaryTextHex)) p.secondaryTextHex = "#A0B4CD";
            if (string.IsNullOrWhiteSpace(p.keyFontFamily)) p.keyFontFamily = "Segoe UI";
            if (string.IsNullOrWhiteSpace(p.keyBorderStyle)) p.keyBorderStyle = "full";
            if (string.IsNullOrWhiteSpace(p.keyBgStyle)) p.keyBgStyle = "solid";
            if (string.IsNullOrWhiteSpace(p.keyLayout)) p.keyLayout = "standard";
            if (string.IsNullOrWhiteSpace(p.keyTextAlign)) p.keyTextAlign = "start";

            p.keySafeInset = Math.Max(0, Math.Min(16, p.keySafeInset));
            p.keyRadius = Math.Max(0, Math.Min(32, p.keyRadius));
            p.keyBorderWidth = Math.Max(1, Math.Min(10, p.keyBorderWidth));
            p.headerAlpha = Math.Max(0, Math.Min(100, p.headerAlpha <= 0 ? 34 : p.headerAlpha));
            p.minimizedOpacity = Math.Max(20, Math.Min(85, p.minimizedOpacity <= 0 ? 45 : p.minimizedOpacity));
            p.keyFontScale = Math.Max(75, Math.Min(135, p.keyFontScale <= 0 ? 100 : p.keyFontScale));
            p.iconSize = Math.Max(16, Math.Min(48, p.iconSize <= 0 ? 22 : p.iconSize));
        }

        private static string SanitizeId(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            string s = Regex.Replace(raw.Trim().ToLowerInvariant(), @"[^a-z0-9\-_]+", "-");
            return s.Trim('-');
        }
    }
}
