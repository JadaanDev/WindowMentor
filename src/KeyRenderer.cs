using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

namespace ScreenDock
{
    internal static class KeyRenderer
    {
        private static readonly Dictionary<string, Bitmap> IconCache = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);

        private static Color ParseHex(string hex, Color fallback)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(hex)) return ColorTranslator.FromHtml(hex.Trim());
            }
            catch { }
            return fallback;
        }

        private static string GetFontFamily(DockConfig cfg)
        {
            return string.IsNullOrWhiteSpace(cfg.keyFontFamily) ? "Segoe UI" : cfg.keyFontFamily.Trim();
        }

        private static float GetFontScale(DockConfig cfg)
        {
            int pct = cfg.keyFontScale <= 0 ? 100 : Math.Max(80, Math.Min(130, cfg.keyFontScale));
            return pct / 100f;
        }

        private static float GetSafeInset(DockConfig cfg)
        {
            return Math.Max(0, Math.Min(16, cfg.keySafeInset));
        }

        private static GraphicsPath CreateRoundedPath(float x, float y, float w, float h, float r)
        {
            var path = new GraphicsPath();
            float maxR = Math.Min(w, h) / 2f;
            float clampedR = Math.Max(1f, Math.Min(r, maxR));
            float d = clampedR * 2f;
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static void FillCardBackground(Graphics g, RectangleF cardRect, float radius, Color baseBg, Color accent, string bgStyle)
        {
            string mode = (bgStyle ?? "solid").ToLowerInvariant();
            using (var path = CreateRoundedPath(cardRect.X, cardRect.Y, cardRect.Width, cardRect.Height, radius))
            {
                if (mode == "gradient")
                {
                    Color topCol = Color.FromArgb(255,
                        Math.Min(255, baseBg.R + 14),
                        Math.Min(255, baseBg.G + 18),
                        Math.Min(255, baseBg.B + 26));
                    Color botCol = Color.FromArgb(255,
                        Math.Max(0, baseBg.R - 8),
                        Math.Max(0, baseBg.G - 8),
                        Math.Max(0, baseBg.B - 8));
                    using (var lg = new LinearGradientBrush(cardRect, topCol, botCol, LinearGradientMode.Vertical))
                        g.FillPath(lg, path);
                }
                else if (mode == "tinted")
                {
                    Color mixTop = Color.FromArgb(255,
                        (baseBg.R * 4 + accent.R) / 5,
                        (baseBg.G * 4 + accent.G) / 5,
                        (baseBg.B * 4 + accent.B) / 5);
                    using (var lg = new LinearGradientBrush(cardRect, mixTop, baseBg, LinearGradientMode.Vertical))
                        g.FillPath(lg, path);
                }
                else
                {
                    using (var sb = new SolidBrush(baseBg))
                        g.FillPath(sb, path);
                }
            }
        }

        private static void DrawCardBorder(Graphics g, RectangleF cardRect, float radius, Color color, float width, string borderStyle, bool isFocused, bool dashed)
        {
            string style = (borderStyle ?? "full").ToLowerInvariant();
            if (style == "none") return;
            if (style == "focus_only" && !isFocused) return;

            if (style == "top_bar" || style == "bottom_bar")
            {
                float barH = Math.Max(3f, Math.Min(10f, width + 1.5f));
                using (var clipPath = CreateRoundedPath(cardRect.X, cardRect.Y, cardRect.Width, cardRect.Height, radius))
                {
                    Region oldClip = g.Clip;
                    g.SetClip(clipPath);
                    using (var br = new SolidBrush(color))
                    {
                        float y = style == "top_bar" ? cardRect.Y : (cardRect.Bottom - barH);
                        g.FillRectangle(br, cardRect.X, y, cardRect.Width, barH);
                    }
                    g.Clip = oldClip;
                }
                // Subtle hairline outline so card stays crisp on dark keycaps
                using (var outlinePen = new Pen(Color.FromArgb(55, color.R, color.G, color.B), 1.25f))
                using (var path = CreateRoundedPath(cardRect.X + 0.6f, cardRect.Y + 0.6f, cardRect.Width - 1.2f, cardRect.Height - 1.2f, radius))
                    g.DrawPath(outlinePen, path);
                return;
            }

            float half = width / 2f;
            float rx = cardRect.X + half;
            float ry = cardRect.Y + half;
            float rw = Math.Max(4f, cardRect.Width - width);
            float rh = Math.Max(4f, cardRect.Height - width);
            float innerR = Math.Max(1f, radius - half * 0.6f);

            using (var pen = new Pen(color, width))
            using (var path = CreateRoundedPath(rx, ry, rw, rh, innerR))
            {
                if (dashed) pen.DashStyle = DashStyle.Dash;
                g.DrawPath(pen, path);
            }
        }

        internal static string RenderKeyboardLangDataUri(string langCode, string nativeName, string cultureName, string customAccentHex)
        {
            var cfg = ConfigService.Current;
            float inset = GetSafeInset(cfg);
            float radius = Math.Max(2, Math.Min(28, cfg.keyRadius));
            float borderW = Math.Max(1.5f, Math.Min(9f, cfg.keyBorderWidth));
            string fontFam = GetFontFamily(cfg);
            float scale = GetFontScale(cfg);

            bool isArabic = string.Equals(langCode, "AR", StringComparison.OrdinalIgnoreCase);
            // Window Mentor brand accents: Shemagh Crimson for AR, Glowing Eye Cyan for EN/others
            Color defaultAccent = isArabic
                ? Color.FromArgb(255, 225, 29, 72)
                : ParseHex(cfg.leftAccentHex, Color.FromArgb(255, 34, 211, 238));
            Color accent = ParseHex(customAccentHex, defaultAccent);
            Color baseBg = ParseHex(cfg.keyBgHex, Color.FromArgb(255, 17, 21, 30));

            RectangleF card = new RectangleF(inset, inset, 144f - inset * 2f, 144f - inset * 2f);

            using (var bmp = new Bitmap(144, 144, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Black);

                FillCardBackground(g, card, radius, baseBg, accent, cfg.keyBgStyle);

                using (var clipPath = CreateRoundedPath(card.X, card.Y, card.Width, card.Height, radius))
                {
                    g.SetClip(clipPath);

                    // Top subtle accent wash
                    using (var hb = new SolidBrush(Color.FromArgb(38, accent.R, accent.G, accent.B)))
                        g.FillRectangle(hb, card.X, card.Y, card.Width, card.Height * 0.28f);

                    var centerSf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };

                    using (var topFont = new Font(fontFam, 8.5f * scale, FontStyle.Bold))
                    using (var topBrush = new SolidBrush(Color.FromArgb(210, accent.R, accent.G, accent.B)))
                        g.DrawString("KEYBOARD", topFont, topBrush, new RectangleF(card.X + 4, card.Y + 4, card.Width - 8, card.Height * 0.22f), centerSf);

                    using (var bigFont = new Font(fontFam, 32f * scale, FontStyle.Bold))
                    using (var bigBrush = new SolidBrush(Color.White))
                        g.DrawString(langCode, bigFont, bigBrush, new RectangleF(card.X + 4, card.Y + card.Height * 0.24f, card.Width - 8, card.Height * 0.44f), centerSf);

                    using (var subFont = new Font(fontFam, 11f * scale, FontStyle.Bold))
                    using (var subBrush = new SolidBrush(accent))
                        g.DrawString(nativeName, subFont, subBrush, new RectangleF(card.X + 6, card.Y + card.Height * 0.67f, card.Width - 12, card.Height * 0.19f), centerSf);

                    if (cfg.showFooterScreen)
                    {
                        using (var footFont = new Font(fontFam, 7.8f, FontStyle.Regular))
                        using (var footBrush = new SolidBrush(Color.FromArgb(145, 190, 200, 215)))
                            g.DrawString(cultureName, footFont, footBrush, new RectangleF(card.X + 6, card.Bottom - 20f, card.Width - 12, 16f), centerSf);
                    }

                    g.ResetClip();
                }

                DrawCardBorder(g, card, radius, accent, borderW, cfg.keyBorderStyle, true, false);
                return BitmapToDataUri(bmp);
            }
        }

        internal static string RenderThrowPairDataUri(int fromNum, int toNum, bool fgOnTo, string customAccentHex)
        {
            var cfg = ConfigService.Current;
            float inset = GetSafeInset(cfg);
            float radius = Math.Max(2, Math.Min(28, cfg.keyRadius));
            float borderW = Math.Max(1.5f, Math.Min(9f, cfg.keyBorderWidth));
            string fontFam = GetFontFamily(cfg);
            float scale = GetFontScale(cfg);

            Color rightCol = ParseHex(customAccentHex, ParseHex(cfg.rightAccentHex, Color.FromArgb(255, 251, 191, 36)));
            Color backCol = ParseHex(cfg.midAccentHex, Color.FromArgb(255, 96, 165, 250));
            Color accent = fgOnTo ? backCol : rightCol;
            Color baseBg = fgOnTo
                ? ParseHex(cfg.keyFocusBgHex, Color.FromArgb(255, 22, 34, 48))
                : ParseHex(cfg.keyBgHex, Color.FromArgb(255, 24, 22, 18));

            RectangleF card = new RectangleF(inset, inset, 144f - inset * 2f, 144f - inset * 2f);

            using (var bmp = new Bitmap(144, 144, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Black);

                FillCardBackground(g, card, radius, baseBg, accent, cfg.keyBgStyle);

                using (var clipPath = CreateRoundedPath(card.X, card.Y, card.Width, card.Height, radius))
                {
                    g.SetClip(clipPath);
                    string bigText = fgOnTo ? (toNum + " → " + fromNum) : (fromNum + " → " + toNum);
                    string subText = fgOnTo ? ("TO SCR " + fromNum) : ("TO SCR " + toNum);
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

                    using (var bigFont = new Font(fontFam, 23f * scale, FontStyle.Bold))
                    using (var bigBrush = new SolidBrush(fgOnTo ? Color.White : accent))
                        g.DrawString(bigText, bigFont, bigBrush, new RectangleF(card.X + 4, card.Y + card.Height * 0.14f, card.Width - 8, card.Height * 0.42f), sf);

                    using (var subFont = new Font(fontFam, 11.5f * scale, FontStyle.Bold))
                    using (var subBrush = new SolidBrush(fgOnTo ? accent : Color.FromArgb(230, 240, 244, 250)))
                        g.DrawString(subText, subFont, subBrush, new RectangleF(card.X + 4, card.Y + card.Height * 0.56f, card.Width - 8, card.Height * 0.22f), sf);

                    using (var hintFont = new Font(fontFam, 8f, FontStyle.Regular))
                    using (var hintBrush = new SolidBrush(Color.FromArgb(135, 190, 200, 215)))
                        g.DrawString("KEEP SIZE", hintFont, hintBrush, new RectangleF(card.X + 4, card.Bottom - 22f, card.Width - 8, 16f), sf);

                    g.ResetClip();
                }

                Color borderColor = fgOnTo ? accent : Color.FromArgb(170, accent.R, accent.G, accent.B);
                DrawCardBorder(g, card, radius, borderColor, fgOnTo ? borderW : Math.Max(2f, borderW - 1.5f), cfg.keyBorderStyle, fgOnTo, false);
                return BitmapToDataUri(bmp);
            }
        }

        internal static string RenderThrowButtonDataUri(string throwMode, bool fgOnRight)
        {
            var cfg = ConfigService.Current;
            float inset = GetSafeInset(cfg);
            Color leftCol = ParseHex(cfg.leftAccentHex, Color.FromArgb(255, 34, 211, 238));
            Color midCol = ParseHex(cfg.midAccentHex, Color.FromArgb(255, 96, 165, 250));
            Color rightCol = ParseHex(cfg.rightAccentHex, Color.FromArgb(255, 251, 191, 36));
            float radius = Math.Max(2, Math.Min(28, cfg.keyRadius));
            float borderW = Math.Max(1.5f, Math.Min(9f, cfg.keyBorderWidth));
            string fontFam = GetFontFamily(cfg);
            float scale = GetFontScale(cfg);

            bool isMid = throwMode == "mid_right";
            Color accent = fgOnRight ? (isMid ? midCol : leftCol) : rightCol;
            string bigText = fgOnRight ? (isMid ? "3 → 1" : "3 → 2") : (isMid ? "1 → 3" : "2 → 3");
            string subText = fgOnRight ? (isMid ? "TO MID" : "TO LEFT") : "TO RIGHT";
            Color baseBg = fgOnRight
                ? ParseHex(cfg.keyFocusBgHex, Color.FromArgb(255, 22, 34, 48))
                : ParseHex(cfg.keyBgHex, Color.FromArgb(255, 24, 22, 18));

            RectangleF card = new RectangleF(inset, inset, 144f - inset * 2f, 144f - inset * 2f);

            using (var bmp = new Bitmap(144, 144, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Black);

                FillCardBackground(g, card, radius, baseBg, accent, cfg.keyBgStyle);

                using (var clipPath = CreateRoundedPath(card.X, card.Y, card.Width, card.Height, radius))
                {
                    g.SetClip(clipPath);
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

                    using (var bigFont = new Font(fontFam, 24f * scale, FontStyle.Bold))
                    using (var bigBrush = new SolidBrush(fgOnRight ? Color.White : accent))
                        g.DrawString(bigText, bigFont, bigBrush, new RectangleF(card.X + 4, card.Y + card.Height * 0.14f, card.Width - 8, card.Height * 0.42f), sf);

                    using (var subFont = new Font(fontFam, 11.5f * scale, FontStyle.Bold))
                    using (var subBrush = new SolidBrush(fgOnRight ? accent : Color.FromArgb(230, 240, 244, 250)))
                        g.DrawString(subText, subFont, subBrush, new RectangleF(card.X + 4, card.Y + card.Height * 0.56f, card.Width - 8, card.Height * 0.22f), sf);

                    using (var hintFont = new Font(fontFam, 8f, FontStyle.Regular))
                    using (var hintBrush = new SolidBrush(Color.FromArgb(135, 190, 200, 215)))
                        g.DrawString("KEEP SIZE", hintFont, hintBrush, new RectangleF(card.X + 4, card.Bottom - 22f, card.Width - 8, 16f), sf);

                    g.ResetClip();
                }

                Color borderColor = fgOnRight ? accent : Color.FromArgb(170, accent.R, accent.G, accent.B);
                DrawCardBorder(g, card, radius, borderColor, fgOnRight ? borderW : Math.Max(2f, borderW - 1.5f), cfg.keyBorderStyle, fgOnRight, false);
                return BitmapToDataUri(bmp);
            }
        }

        internal static string RenderMaximizeToggleDataUri(bool isMaximized)
        {
            var cfg = ConfigService.Current;
            float inset = GetSafeInset(cfg);
            float radius = Math.Max(2, Math.Min(28, cfg.keyRadius));
            float borderW = Math.Max(1.5f, Math.Min(9f, cfg.keyBorderWidth));
            string fontFam = GetFontFamily(cfg);
            float scale = GetFontScale(cfg);

            Color accent = isMaximized
                ? ParseHex(cfg.leftAccentHex, Color.FromArgb(255, 56, 189, 248))
                : Color.FromArgb(255, 148, 163, 184);
            Color baseBg = isMaximized
                ? ParseHex(cfg.keyFocusBgHex, Color.FromArgb(255, 22, 34, 48))
                : ParseHex(cfg.keyBgHex, Color.FromArgb(255, 18, 20, 26));

            RectangleF card = new RectangleF(inset, inset, 144f - inset * 2f, 144f - inset * 2f);

            using (var bmp = new Bitmap(144, 144, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Black);

                FillCardBackground(g, card, radius, baseBg, accent, cfg.keyBgStyle);

                using (var clipPath = CreateRoundedPath(card.X, card.Y, card.Width, card.Height, radius))
                {
                    g.SetClip(clipPath);

                    float boxW = card.Width * 0.62f;
                    float boxH = card.Height * 0.46f;
                    float boxX = card.X + (card.Width - boxW) / 2f;
                    float boxY = card.Y + card.Height * 0.14f;

                    using (var framePen = new Pen(accent, 3.5f))
                    using (var fp = CreateRoundedPath(boxX, boxY, boxW, boxH, 7f))
                        g.DrawPath(framePen, fp);

                    if (isMaximized)
                    {
                        using (var fill = new SolidBrush(Color.FromArgb(190, accent.R, accent.G, accent.B)))
                            g.FillRectangle(fill, boxX + 7f, boxY + 7f, boxW - 14f, boxH - 14f);
                    }
                    else
                    {
                        using (var fill = new SolidBrush(Color.FromArgb(180, 226, 232, 240)))
                            g.FillRectangle(fill, boxX + 15f, boxY + 12f, boxW - 30f, boxH - 24f);
                    }

                    using (var f = new Font(fontFam, 11f * scale, FontStyle.Bold))
                    using (var tb = new SolidBrush(isMaximized ? Color.White : Color.FromArgb(215, 210, 220, 235)))
                    {
                        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                        g.DrawString(isMaximized ? "100% MAX" : "MAXIMIZE", f, tb, new RectangleF(card.X + 4, card.Bottom - 36f, card.Width - 8, 28f), sf);
                    }

                    g.ResetClip();
                }

                DrawCardBorder(g, card, radius, isMaximized ? accent : Color.FromArgb(75, 148, 163, 184), isMaximized ? borderW : 2f, cfg.keyBorderStyle, isMaximized, false);
                return BitmapToDataUri(bmp);
            }
        }

        internal static string RenderKeyImageDataUri(SlotContext sc, WindowInfo win, int screenNum)
        {
            var cfg = ConfigService.Current;
            float inset = GetSafeInset(cfg);
            float radius = Math.Max(2, Math.Min(28, cfg.keyRadius));
            float borderW = Math.Max(1.5f, Math.Min(9f, cfg.keyBorderWidth));
            string fontFam = GetFontFamily(cfg);
            float scale = GetFontScale(cfg);
            string layout = (cfg.keyLayout ?? "standard").ToLowerInvariant();
            bool centerAlign = string.Equals(cfg.keyTextAlign, "center", StringComparison.OrdinalIgnoreCase);

            Color customBg = ParseHex(cfg.keyBgHex, Color.FromArgb(255, 20, 23, 29));
            Color focusBg = ParseHex(cfg.keyFocusBgHex, Color.FromArgb(255, 26, 36, 52));

            RectangleF card = new RectangleF(inset, inset, 144f - inset * 2f, 144f - inset * 2f);

            using (var bmp = new Bitmap(144, 144, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.Clear(Color.Black);

                Color defaultAccent = screenNum == 2
                    ? ParseHex(cfg.leftAccentHex, Color.FromArgb(255, 34, 211, 238))
                    : (screenNum == 3
                        ? ParseHex(cfg.rightAccentHex, Color.FromArgb(255, 251, 191, 36))
                        : ParseHex(cfg.midAccentHex, Color.FromArgb(255, 96, 165, 250)));
                Color accent = ParseHex(sc.CustomAccentHex, defaultAccent);

                string slotTag = (sc.IsStable ? "S" : "R") + (sc.SlotIndex + 1);

                if (win == null)
                {
                    FillCardBackground(g, card, radius, Color.FromArgb(255, 14, 17, 23), accent, "solid");
                    DrawCardBorder(g, card, radius, Color.FromArgb(55, accent.R, accent.G, accent.B), 1.8f, "full", false, false);
                    using (var f = new Font(fontFam, 10f * scale, FontStyle.Regular))
                    using (var b = new SolidBrush(Color.FromArgb(85, 180, 190, 205)))
                    {
                        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                        g.DrawString("Scr " + screenNum + " · " + slotTag, f, b, card, sf);
                    }
                    return BitmapToDataUri(bmp);
                }

                Color bgColor = win.IsFocused ? focusBg : (win.IsMinimized ? Color.FromArgb(255, 14, 16, 20) : customBg);
                FillCardBackground(g, card, radius, bgColor, accent, cfg.keyBgStyle);

                float minAlpha = Math.Max(25, Math.Min(80, cfg.minimizedOpacity <= 0 ? 45 : cfg.minimizedOpacity)) / 100f;
                Bitmap appIcon = cfg.showAppIcon ? GetCachedAppIcon(win.Hwnd, win.ExePath) : null;

                using (var clipPath = CreateRoundedPath(card.X, card.Y, card.Width, card.Height, radius))
                {
                    g.SetClip(clipPath);

                    float padX = 9f;
                    float innerX = card.X + padX;
                    float innerW = card.Width - padX * 2f;

                    if (layout == "icon_focus")
                    {
                        // Centered large icon + title underneath
                        float iconSize = Math.Min(46f, card.Height * 0.38f);
                        float iconX = card.X + (card.Width - iconSize) / 2f;
                        float iconY = card.Y + 12f;

                        if (appIcon != null)
                        {
                            DrawAppIcon(g, appIcon, iconX, iconY, iconSize, win.IsMinimized, minAlpha);
                        }

                        if (win.IsFocused && cfg.showFocusDot)
                        {
                            using (var glow = new SolidBrush(Color.FromArgb(95, accent.R, accent.G, accent.B)))
                                g.FillEllipse(glow, card.Right - 22f, card.Y + 8f, 14f, 14f);
                            using (var dot = new SolidBrush(accent))
                                g.FillEllipse(dot, card.Right - 19f, card.Y + 11f, 8f, 8f);
                        }

                        Color primaryColor = win.IsMinimized ? Color.FromArgb((int)(255 * minAlpha), 210, 220, 235) : Color.FromArgb(255, 245, 248, 252);
                        float textTop = appIcon != null ? (iconY + iconSize + 5f) : (card.Y + 16f);
                        float textH = Math.Max(22f, card.Bottom - textTop - (cfg.showFooterScreen || cfg.showSlotTag ? 20f : 8f));
                        using (var pf = new Font(fontFam, 11.5f * scale, FontStyle.Bold))
                        using (var pb = new SolidBrush(primaryColor))
                        {
                            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near, Trimming = StringTrimming.EllipsisWord };
                            g.DrawString(win.PrimaryLine, pf, pb, new RectangleF(innerX, textTop, innerW, textH), sf);
                        }
                    }
                    else
                    {
                        bool showHeader = layout == "standard" && (cfg.showAppIcon || cfg.showAppBadge || cfg.showFocusDot);
                        float headerH = showHeader ? 34f : 6f;

                        if (showHeader)
                        {
                            int headerAlpha = win.IsMinimized ? 18 : (win.IsFocused ? 55 : 28);
                            using (var hb = new SolidBrush(Color.FromArgb(headerAlpha, accent.R, accent.G, accent.B)))
                                g.FillRectangle(hb, card.X, card.Y, card.Width, headerH);

                            float badgeStartX = innerX;
                            if (appIcon != null)
                            {
                                DrawAppIcon(g, appIcon, innerX, card.Y + 6f, 22f, win.IsMinimized, minAlpha);
                                badgeStartX += 27f;
                            }

                            if (cfg.showAppBadge)
                            {
                                Color badgeColor = win.IsMinimized
                                    ? Color.FromArgb((int)(220 * minAlpha), 175, 185, 200)
                                    : (win.IsFocused ? Color.White : Color.FromArgb(225, 200, 215, 235));
                                float badgeW = Math.Max(20f, card.Right - badgeStartX - (cfg.showFocusDot ? 22f : 8f));
                                using (var bf = new Font(fontFam, 9.8f * scale, FontStyle.Bold))
                                using (var bb = new SolidBrush(badgeColor))
                                {
                                    var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
                                    g.DrawString(win.AppBadge, bf, bb, new RectangleF(badgeStartX, card.Y + 8f, badgeW, 20f), sf);
                                }
                            }

                            if (win.IsFocused && cfg.showFocusDot)
                            {
                                using (var glow = new SolidBrush(Color.FromArgb(95, accent.R, accent.G, accent.B)))
                                    g.FillEllipse(glow, card.Right - 22f, card.Y + 9f, 15f, 15f);
                                using (var dot = new SolidBrush(accent))
                                    g.FillEllipse(dot, card.Right - 18.5f, card.Y + 12.5f, 8f, 8f);
                            }
                            else if (win.IsMinimized && cfg.showFocusDot)
                            {
                                using (var mp = new Pen(Color.FromArgb(155, 160, 170, 185), 2.2f))
                                    g.DrawLine(mp, card.Right - 20f, card.Y + 17f, card.Right - 9f, card.Y + 17f);
                            }
                        }

                        Color primaryColor = win.IsMinimized
                            ? Color.FromArgb((int)(255 * minAlpha), 200, 210, 225)
                            : Color.FromArgb(255, 245, 248, 252);

                        bool hasSecondary = cfg.showSecondaryLine && !string.IsNullOrWhiteSpace(win.SecondaryLine);
                        float footerReserve = (cfg.showFooterScreen || cfg.showSlotTag) ? 20f : 6f;
                        float bodyTop = card.Y + headerH + 5f;
                        float bodyH = Math.Max(24f, card.Bottom - bodyTop - footerReserve);

                        RectangleF primaryRect = hasSecondary
                            ? new RectangleF(innerX, bodyTop, innerW, bodyH * 0.68f)
                            : new RectangleF(innerX, bodyTop, innerW, bodyH);

                        float baseSize = win.PrimaryLine.Length <= 14 ? 13.5f : (win.PrimaryLine.Length <= 26 ? 11.8f : 10.5f);
                        if (layout == "compact") baseSize += 1.2f;

                        using (var pf = new Font(fontFam, baseSize * scale, FontStyle.Bold))
                        using (var pb = new SolidBrush(primaryColor))
                        {
                            var sf = new StringFormat
                            {
                                Alignment = centerAlign ? StringAlignment.Center : StringAlignment.Near,
                                LineAlignment = StringAlignment.Near,
                                Trimming = StringTrimming.EllipsisWord
                            };
                            g.DrawString(win.PrimaryLine, pf, pb, primaryRect, sf);
                        }

                        if (hasSecondary)
                        {
                            Color secColor = win.IsMinimized
                                ? Color.FromArgb((int)(180 * minAlpha), 150, 165, 180)
                                : Color.FromArgb(190, 160, 180, 205);
                            using (var sfFont = new Font(fontFam, 8.8f * scale, FontStyle.Regular))
                            using (var sb = new SolidBrush(secColor))
                            {
                                var sf = new StringFormat
                                {
                                    Alignment = centerAlign ? StringAlignment.Center : StringAlignment.Near,
                                    Trimming = StringTrimming.EllipsisCharacter,
                                    FormatFlags = StringFormatFlags.NoWrap
                                };
                                g.DrawString(win.SecondaryLine, sfFont, sb, new RectangleF(innerX, primaryRect.Bottom + 1f, innerW, 18f), sf);
                            }
                        }
                    }

                    // Footer: Screen # and/or Slot Tag
                    if (cfg.showFooterScreen || cfg.showSlotTag)
                    {
                        string footerText = cfg.showFooterScreen && cfg.showSlotTag
                            ? ("Scr " + screenNum + " · " + slotTag)
                            : (cfg.showFooterScreen ? ("Screen " + screenNum) : slotTag);

                        using (var tagFont = new Font(fontFam, 8f, FontStyle.Bold))
                        using (var tagBrush = new SolidBrush(Color.FromArgb(win.IsFocused ? 220 : 135, accent.R, accent.G, accent.B)))
                        {
                            var sf = new StringFormat
                            {
                                Alignment = centerAlign ? StringAlignment.Center : StringAlignment.Far,
                                LineAlignment = StringAlignment.Far
                            };
                            g.DrawString(footerText, tagFont, tagBrush, new RectangleF(innerX, card.Bottom - 20f, innerW, 15f), sf);
                        }
                    }

                    g.ResetClip();
                }

                // Draw hardware-safe border inside the card bounds
                if (win.IsFocused)
                {
                    DrawCardBorder(g, card, radius, accent, borderW, cfg.keyBorderStyle, true, false);
                }
                else if (win.IsTopVisibleOnDisplay)
                {
                    DrawCardBorder(g, card, radius, Color.FromArgb(125, 220, 230, 245), Math.Min(borderW, 2.5f), cfg.keyBorderStyle, false, false);
                }
                else if (win.IsMinimized)
                {
                    DrawCardBorder(g, card, radius, Color.FromArgb(65, 130, 140, 155), 1.5f, cfg.keyBorderStyle, false, true);
                }
                else
                {
                    DrawCardBorder(g, card, radius, Color.FromArgb(60, 100, 115, 135), 1.5f, cfg.keyBorderStyle, false, false);
                }

                return BitmapToDataUri(bmp);
            }
        }

        private static void DrawAppIcon(Graphics g, Bitmap appIcon, float x, float y, float size, bool isMinimized, float minAlpha)
        {
            if (isMinimized)
            {
                using (var ia = new ImageAttributes())
                {
                    ia.SetColorMatrix(new ColorMatrix { Matrix33 = minAlpha });
                    g.DrawImage(appIcon, new Rectangle((int)x, (int)y, (int)size, (int)size), 0, 0, appIcon.Width, appIcon.Height, GraphicsUnit.Pixel, ia);
                }
            }
            else
            {
                g.DrawImage(appIcon, x, y, size, size);
            }
        }

        private static string BitmapToDataUri(Bitmap bmp)
        {
            using (var ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Png);
                return "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
            }
        }

        private static Bitmap GetCachedAppIcon(IntPtr hWnd, string exePath)
        {
            string cacheKey = !string.IsNullOrEmpty(exePath) ? exePath : ("hwnd:" + hWnd.ToInt64());
            Bitmap cached;
            if (IconCache.TryGetValue(cacheKey, out cached)) return cached;

            Bitmap result = null;
            try
            {
                if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                {
                    using (Icon ico = Icon.ExtractAssociatedIcon(exePath))
                    {
                        if (ico != null) result = ico.ToBitmap();
                    }
                }

                if (result == null)
                {
                    IntPtr hIcon;
                    Win32Native.SendMessageTimeout(hWnd, Win32Native.WM_GETICON, new IntPtr(1), IntPtr.Zero, Win32Native.SMTO_ABORTIFHUNG, 100, out hIcon);
                    if (hIcon == IntPtr.Zero) Win32Native.SendMessageTimeout(hWnd, Win32Native.WM_GETICON, IntPtr.Zero, IntPtr.Zero, Win32Native.SMTO_ABORTIFHUNG, 100, out hIcon);
                    if (hIcon == IntPtr.Zero) hIcon = Win32Native.GetClassLongPtr64(hWnd, Win32Native.GCLP_HICON);
                    if (hIcon == IntPtr.Zero) hIcon = Win32Native.GetClassLongPtr64(hWnd, Win32Native.GCLP_HICONSM);
                    if (hIcon != IntPtr.Zero)
                    {
                        using (Icon ico = Icon.FromHandle(hIcon))
                            result = ico.ToBitmap();
                    }
                }
            }
            catch { }

            IconCache[cacheKey] = result;
            return result;
        }
    }
}
