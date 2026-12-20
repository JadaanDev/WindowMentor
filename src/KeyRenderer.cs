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

        private static GraphicsPath CreateRoundedPath(float x, float y, float w, float h, float r)
        {
            var path = new GraphicsPath();
            if (r <= 1f)
            {
                path.AddRectangle(new RectangleF(x, y, w, h));
                return path;
            }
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
                else if (mode == "radial_glow")
                {
                    using (var sb = new SolidBrush(baseBg))
                        g.FillPath(sb, path);
                    using (var pgb = new PathGradientBrush(path))
                    {
                        pgb.CenterPoint = new PointF(cardRect.X + cardRect.Width * 0.5f, cardRect.Y + cardRect.Height * 0.25f);
                        pgb.CenterColor = Color.FromArgb(72, accent.R, accent.G, accent.B);
                        pgb.SurroundColors = new[] { Color.FromArgb(0, accent.R, accent.G, accent.B) };
                        g.FillPath(pgb, path);
                    }
                }
                else
                {
                    using (var sb = new SolidBrush(baseBg))
                        g.FillPath(sb, path);
                }
            }
        }

        private static void DrawCardBorder(Graphics g, RectangleF cardRect, float radius, Color color, float width, string borderStyle, bool isFocused, bool dashed, bool focusGlow)
        {
            string style = (borderStyle ?? "full").ToLowerInvariant();
            if (style == "none") return;
            if (style == "focus_only" && !isFocused) return;

            if (isFocused && focusGlow)
            {
                using (var glowPen = new Pen(Color.FromArgb(55, color.R, color.G, color.B), width + 4f))
                using (var glowPath = CreateRoundedPath(cardRect.X + 1f, cardRect.Y + 1f, cardRect.Width - 2f, cardRect.Height - 2f, radius))
                    g.DrawPath(glowPen, glowPath);
            }

            if (style == "top_bar" || style == "bottom_bar" || style == "left_bar")
            {
                float barThickness = Math.Max(3f, Math.Min(10f, width + 1.5f));
                using (var clipPath = CreateRoundedPath(cardRect.X, cardRect.Y, cardRect.Width, cardRect.Height, radius))
                {
                    Region oldClip = g.Clip;
                    g.SetClip(clipPath);
                    using (var br = new SolidBrush(color))
                    {
                        if (style == "top_bar") g.FillRectangle(br, cardRect.X, cardRect.Y, cardRect.Width, barThickness);
                        else if (style == "bottom_bar") g.FillRectangle(br, cardRect.X, cardRect.Bottom - barThickness, cardRect.Width, barThickness);
                        else g.FillRectangle(br, cardRect.X, cardRect.Y, barThickness, cardRect.Height);
                    }
                    g.Clip = oldClip;
                }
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

            if (style == "double_ring" && rw > 16f && rh > 16f)
            {
                float gap = width + 2.5f;
                using (var innerPen = new Pen(Color.FromArgb(145, color.R, color.G, color.B), 1.4f))
                using (var innerPath = CreateRoundedPath(cardRect.X + gap, cardRect.Y + gap, cardRect.Width - gap * 2f, cardRect.Height - gap * 2f, Math.Max(1f, radius - gap * 0.6f)))
                    g.DrawPath(innerPen, innerPath);
            }
        }

        internal static string RenderPreviewDataUri(ButtonStyleProfile style, string kind)
        {
            ButtonStyleSdk.Normalize(style);
            string k = (kind ?? "window_focused").ToLowerInvariant();
            if (k == "keyboard")
            {
                return RenderKeyboardLangWithStyle(style, "AR", "العربية", "ar-SA", null);
            }
            if (k == "throw")
            {
                return RenderThrowButtonWithStyle(style, "mid_right", false);
            }
            if (k == "window_idle")
            {
                var sc = new SlotContext { IsStable = true, SlotIndex = 0 };
                var win = new WindowInfo
                {
                    AppBadge = "Chrome",
                    PrimaryLine = "Window Mentor",
                    SecondaryLine = "GitHub Releases",
                    IsFocused = false,
                    IsTopVisibleOnDisplay = true,
                    IsMinimized = false
                };
                return RenderKeyWithStyle(style, sc, win, 1);
            }
            else
            {
                var sc = new SlotContext { IsStable = true, SlotIndex = 0 };
                var win = new WindowInfo
                {
                    AppBadge = "VS Code",
                    PrimaryLine = "ScreenDock",
                    SecondaryLine = "ButtonStyleSdk.cs",
                    IsFocused = true,
                    IsTopVisibleOnDisplay = true,
                    IsMinimized = false
                };
                return RenderKeyWithStyle(style, sc, win, 2);
            }
        }

        internal static string RenderKeyboardLangDataUri(string langCode, string nativeName, string cultureName, string customAccentHex)
        {
            return RenderKeyboardLangWithStyle(ButtonStyleSdk.FromConfig(ConfigService.Current), langCode, nativeName, cultureName, customAccentHex);
        }

        internal static string RenderKeyboardLangWithStyle(ButtonStyleProfile style, string langCode, string nativeName, string cultureName, string customAccentHex)
        {
            float inset = style.keySafeInset;
            float radius = style.keyRadius;
            float borderW = style.keyBorderWidth;
            string fontFam = style.keyFontFamily;
            float scale = style.keyFontScale / 100f;

            bool isArabic = string.Equals(langCode, "AR", StringComparison.OrdinalIgnoreCase);
            Color defaultAccent = isArabic
                ? ParseHex(style.keyboardArabicHex, Color.FromArgb(255, 225, 29, 72))
                : ParseHex(style.keyboardOtherHex, ParseHex(style.leftAccentHex, Color.FromArgb(255, 34, 211, 238)));
            Color accent = ParseHex(customAccentHex, defaultAccent);
            Color baseBg = ParseHex(style.keyBgHex, Color.FromArgb(255, 17, 21, 30));
            Color textCol = ParseHex(style.textHex, Color.White);

            RectangleF card = new RectangleF(inset, inset, 144f - inset * 2f, 144f - inset * 2f);

            using (var bmp = new Bitmap(144, 144, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Black);

                FillCardBackground(g, card, radius, baseBg, accent, style.keyBgStyle);

                using (var clipPath = CreateRoundedPath(card.X, card.Y, card.Width, card.Height, radius))
                {
                    g.SetClip(clipPath);

                    int hAlpha = (int)(Math.Max(0, Math.Min(100, style.headerAlpha)) * 1.4f);
                    using (var hb = new SolidBrush(Color.FromArgb(hAlpha, accent.R, accent.G, accent.B)))
                        g.FillRectangle(hb, card.X, card.Y, card.Width, card.Height * 0.27f);

                    var centerSf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };

                    using (var topFont = new Font(fontFam, 8.2f * scale, FontStyle.Bold))
                    using (var topBrush = new SolidBrush(Color.FromArgb(220, accent.R, accent.G, accent.B)))
                        g.DrawString("KEYBOARD", topFont, topBrush, new RectangleF(card.X + 4, card.Y + 4, card.Width - 8, card.Height * 0.21f), centerSf);

                    using (var bigFont = new Font(fontFam, 31f * scale, FontStyle.Bold))
                    using (var bigBrush = new SolidBrush(textCol))
                        g.DrawString(langCode, bigFont, bigBrush, new RectangleF(card.X + 4, card.Y + card.Height * 0.24f, card.Width - 8, card.Height * 0.44f), centerSf);

                    using (var subFont = new Font(fontFam, 10.8f * scale, FontStyle.Bold))
                    using (var subBrush = new SolidBrush(accent))
                        g.DrawString(nativeName, subFont, subBrush, new RectangleF(card.X + 6, card.Y + card.Height * 0.67f, card.Width - 12, card.Height * 0.19f), centerSf);

                    if (style.showFooterScreen)
                    {
                        using (var footFont = new Font(fontFam, 7.8f, FontStyle.Regular))
                        using (var footBrush = new SolidBrush(ParseHex(style.secondaryTextHex, Color.FromArgb(145, 190, 200, 215))))
                            g.DrawString(cultureName, footFont, footBrush, new RectangleF(card.X + 6, card.Bottom - 20f, card.Width - 12, 16f), centerSf);
                    }

                    g.ResetClip();
                }

                DrawCardBorder(g, card, radius, accent, borderW, style.keyBorderStyle, true, false, style.focusGlow);
                return BitmapToDataUri(bmp);
            }
        }

        internal static string RenderThrowPairDataUri(int fromNum, int toNum, bool fgOnTo, string customAccentHex)
        {
            var style = ButtonStyleSdk.FromConfig(ConfigService.Current);
            float inset = style.keySafeInset;
            float radius = style.keyRadius;
            float borderW = style.keyBorderWidth;
            string fontFam = style.keyFontFamily;
            float scale = style.keyFontScale / 100f;

            Color rightCol = ParseHex(customAccentHex, ParseHex(style.rightAccentHex, Color.FromArgb(255, 251, 191, 36)));
            Color backCol = ParseHex(style.midAccentHex, Color.FromArgb(255, 59, 130, 246));
            Color accent = fgOnTo ? backCol : rightCol;
            Color baseBg = fgOnTo ? ParseHex(style.keyFocusBgHex, Color.FromArgb(255, 24, 34, 53)) : ParseHex(style.keyBgHex, Color.FromArgb(255, 17, 21, 30));

            RectangleF card = new RectangleF(inset, inset, 144f - inset * 2f, 144f - inset * 2f);

            using (var bmp = new Bitmap(144, 144, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Black);

                FillCardBackground(g, card, radius, baseBg, accent, style.keyBgStyle);

                using (var clipPath = CreateRoundedPath(card.X, card.Y, card.Width, card.Height, radius))
                {
                    g.SetClip(clipPath);
                    string bigText = fgOnTo ? (toNum + " → " + fromNum) : (fromNum + " → " + toNum);
                    string subText = fgOnTo ? ("TO SCR " + fromNum) : ("TO SCR " + toNum);
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

                    using (var bigFont = new Font(fontFam, 23f * scale, FontStyle.Bold))
                    using (var bigBrush = new SolidBrush(fgOnTo ? ParseHex(style.textHex, Color.White) : accent))
                        g.DrawString(bigText, bigFont, bigBrush, new RectangleF(card.X + 4, card.Y + card.Height * 0.14f, card.Width - 8, card.Height * 0.42f), sf);

                    using (var subFont = new Font(fontFam, 11.2f * scale, FontStyle.Bold))
                    using (var subBrush = new SolidBrush(fgOnTo ? accent : ParseHex(style.textHex, Color.White)))
                        g.DrawString(subText, subFont, subBrush, new RectangleF(card.X + 4, card.Y + card.Height * 0.56f, card.Width - 8, card.Height * 0.22f), sf);

                    using (var hintFont = new Font(fontFam, 8f, FontStyle.Regular))
                    using (var hintBrush = new SolidBrush(ParseHex(style.secondaryTextHex, Color.FromArgb(140, 190, 200, 215))))
                        g.DrawString("KEEP SIZE", hintFont, hintBrush, new RectangleF(card.X + 4, card.Bottom - 22f, card.Width - 8, 16f), sf);

                    g.ResetClip();
                }

                Color borderColor = fgOnTo ? accent : Color.FromArgb(175, accent.R, accent.G, accent.B);
                DrawCardBorder(g, card, radius, borderColor, fgOnTo ? borderW : Math.Max(2f, borderW - 1.5f), style.keyBorderStyle, fgOnTo, false, style.focusGlow);
                return BitmapToDataUri(bmp);
            }
        }

        internal static string RenderThrowButtonDataUri(string throwMode, bool fgOnRight)
        {
            return RenderThrowButtonWithStyle(ButtonStyleSdk.FromConfig(ConfigService.Current), throwMode, fgOnRight);
        }

        internal static string RenderThrowButtonWithStyle(ButtonStyleProfile style, string throwMode, bool fgOnRight)
        {
            float inset = style.keySafeInset;
            Color leftCol = ParseHex(style.leftAccentHex, Color.FromArgb(255, 34, 211, 238));
            Color midCol = ParseHex(style.midAccentHex, Color.FromArgb(255, 59, 130, 246));
            Color rightCol = ParseHex(style.rightAccentHex, Color.FromArgb(255, 251, 191, 36));
            float radius = style.keyRadius;
            float borderW = style.keyBorderWidth;
            string fontFam = style.keyFontFamily;
            float scale = style.keyFontScale / 100f;

            bool isMid = throwMode == "mid_right";
            Color accent = fgOnRight ? (isMid ? midCol : leftCol) : rightCol;
            string bigText = fgOnRight ? (isMid ? "3 → 1" : "3 → 2") : (isMid ? "1 → 3" : "2 → 3");
            string subText = fgOnRight ? (isMid ? "TO MID" : "TO LEFT") : "TO RIGHT";
            Color baseBg = fgOnRight ? ParseHex(style.keyFocusBgHex, Color.FromArgb(255, 24, 34, 53)) : ParseHex(style.keyBgHex, Color.FromArgb(255, 17, 21, 30));

            RectangleF card = new RectangleF(inset, inset, 144f - inset * 2f, 144f - inset * 2f);

            using (var bmp = new Bitmap(144, 144, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Black);

                FillCardBackground(g, card, radius, baseBg, accent, style.keyBgStyle);

                using (var clipPath = CreateRoundedPath(card.X, card.Y, card.Width, card.Height, radius))
                {
                    g.SetClip(clipPath);
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

                    using (var bigFont = new Font(fontFam, 23.5f * scale, FontStyle.Bold))
                    using (var bigBrush = new SolidBrush(fgOnRight ? ParseHex(style.textHex, Color.White) : accent))
                        g.DrawString(bigText, bigFont, bigBrush, new RectangleF(card.X + 4, card.Y + card.Height * 0.14f, card.Width - 8, card.Height * 0.42f), sf);

                    using (var subFont = new Font(fontFam, 11.2f * scale, FontStyle.Bold))
                    using (var subBrush = new SolidBrush(fgOnRight ? accent : ParseHex(style.textHex, Color.White)))
                        g.DrawString(subText, subFont, subBrush, new RectangleF(card.X + 4, card.Y + card.Height * 0.56f, card.Width - 8, card.Height * 0.22f), sf);

                    using (var hintFont = new Font(fontFam, 8f, FontStyle.Regular))
                    using (var hintBrush = new SolidBrush(ParseHex(style.secondaryTextHex, Color.FromArgb(140, 190, 200, 215))))
                        g.DrawString("KEEP SIZE", hintFont, hintBrush, new RectangleF(card.X + 4, card.Bottom - 22f, card.Width - 8, 16f), sf);

                    g.ResetClip();
                }

                Color borderColor = fgOnRight ? accent : Color.FromArgb(175, accent.R, accent.G, accent.B);
                DrawCardBorder(g, card, radius, borderColor, fgOnRight ? borderW : Math.Max(2f, borderW - 1.5f), style.keyBorderStyle, fgOnRight, false, style.focusGlow);
                return BitmapToDataUri(bmp);
            }
        }

        internal static string RenderMaximizeToggleDataUri(bool isMaximized)
        {
            var style = ButtonStyleSdk.FromConfig(ConfigService.Current);
            float inset = style.keySafeInset;
            float radius = style.keyRadius;
            float borderW = style.keyBorderWidth;
            string fontFam = style.keyFontFamily;
            float scale = style.keyFontScale / 100f;

            Color accent = isMaximized
                ? ParseHex(style.leftAccentHex, Color.FromArgb(255, 34, 211, 238))
                : Color.FromArgb(255, 148, 163, 184);
            Color baseBg = isMaximized ? ParseHex(style.keyFocusBgHex, Color.FromArgb(255, 24, 34, 53)) : ParseHex(style.keyBgHex, Color.FromArgb(255, 17, 21, 30));

            RectangleF card = new RectangleF(inset, inset, 144f - inset * 2f, 144f - inset * 2f);

            using (var bmp = new Bitmap(144, 144, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Black);

                FillCardBackground(g, card, radius, baseBg, accent, style.keyBgStyle);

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
                    using (var tb = new SolidBrush(isMaximized ? ParseHex(style.textHex, Color.White) : ParseHex(style.secondaryTextHex, Color.FromArgb(215, 210, 220, 235))))
                    {
                        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                        g.DrawString(isMaximized ? "100% MAX" : "MAXIMIZE", f, tb, new RectangleF(card.X + 4, card.Bottom - 36f, card.Width - 8, 28f), sf);
                    }

                    g.ResetClip();
                }

                DrawCardBorder(g, card, radius, isMaximized ? accent : Color.FromArgb(75, 148, 163, 184), isMaximized ? borderW : 2f, style.keyBorderStyle, isMaximized, false, style.focusGlow);
                return BitmapToDataUri(bmp);
            }
        }

        internal static string RenderKeyImageDataUri(SlotContext sc, WindowInfo win, int screenNum)
        {
            return RenderKeyWithStyle(ButtonStyleSdk.FromConfig(ConfigService.Current), sc, win, screenNum);
        }

        internal static string RenderKeyWithStyle(ButtonStyleProfile style, SlotContext sc, WindowInfo win, int screenNum)
        {
            float inset = style.keySafeInset;
            float radius = style.keyRadius;
            float borderW = style.keyBorderWidth;
            string fontFam = style.keyFontFamily;
            float scale = style.keyFontScale / 100f;
            string layout = (style.keyLayout ?? "standard").ToLowerInvariant();
            bool centerAlign = string.Equals(style.keyTextAlign, "center", StringComparison.OrdinalIgnoreCase);

            Color customBg = ParseHex(style.keyBgHex, Color.FromArgb(255, 17, 21, 30));
            Color focusBg = ParseHex(style.keyFocusBgHex, Color.FromArgb(255, 24, 34, 53));
            Color mainTextCol = ParseHex(style.textHex, Color.FromArgb(255, 245, 248, 252));
            Color secTextCol = ParseHex(style.secondaryTextHex, Color.FromArgb(190, 160, 180, 205));

            RectangleF card = new RectangleF(inset, inset, 144f - inset * 2f, 144f - inset * 2f);

            using (var bmp = new Bitmap(144, 144, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.Clear(Color.Black);

                Color defaultAccent = screenNum == 2
                    ? ParseHex(style.leftAccentHex, Color.FromArgb(255, 34, 211, 238))
                    : (screenNum == 3
                        ? ParseHex(style.rightAccentHex, Color.FromArgb(255, 251, 191, 36))
                        : ParseHex(style.midAccentHex, Color.FromArgb(255, 59, 130, 246)));
                Color accent = ParseHex(sc.CustomAccentHex, defaultAccent);

                string slotTag = (sc.IsStable ? "S" : "R") + (sc.SlotIndex + 1);

                if (win == null)
                {
                    FillCardBackground(g, card, radius, Color.FromArgb(255, 13, 16, 23), accent, "solid");
                    DrawCardBorder(g, card, radius, Color.FromArgb(55, accent.R, accent.G, accent.B), 1.8f, "full", false, false, false);
                    using (var f = new Font(fontFam, 10f * scale, FontStyle.Regular))
                    using (var b = new SolidBrush(Color.FromArgb(90, 180, 190, 205)))
                    {
                        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                        g.DrawString("Scr " + screenNum + " · " + slotTag, f, b, card, sf);
                    }
                    return BitmapToDataUri(bmp);
                }

                Color bgColor = win.IsFocused ? focusBg : (win.IsMinimized ? Color.FromArgb(255, 13, 15, 20) : customBg);
                FillCardBackground(g, card, radius, bgColor, accent, style.keyBgStyle);

                float minAlpha = Math.Max(20, Math.Min(85, style.minimizedOpacity)) / 100f;
                Bitmap appIcon = (style.showAppIcon && win.Hwnd != IntPtr.Zero) ? GetCachedAppIcon(win.Hwnd, win.ExePath) : null;

                using (var clipPath = CreateRoundedPath(card.X, card.Y, card.Width, card.Height, radius))
                {
                    g.SetClip(clipPath);

                    float padX = 9f;
                    float innerX = card.X + padX;
                    float innerW = card.Width - padX * 2f;
                    string badgeText = style.uppercaseBadge ? (win.AppBadge ?? "").ToUpperInvariant() : (win.AppBadge ?? "");

                    if (layout == "icon_focus")
                    {
                        float iconSz = Math.Max(28f, Math.Min(48f, style.iconSize));
                        float iconX = card.X + (card.Width - iconSz) / 2f;
                        float iconY = card.Y + 12f;

                        if (appIcon != null)
                        {
                            DrawAppIcon(g, appIcon, iconX, iconY, iconSz, win.IsMinimized, minAlpha);
                        }
                        else if (style.showAppIcon)
                        {
                            DrawMonogramBadge(g, badgeText, accent, iconX, iconY, iconSz);
                        }

                        if (win.IsFocused && style.showFocusDot)
                        {
                            using (var glow = new SolidBrush(Color.FromArgb(95, accent.R, accent.G, accent.B)))
                                g.FillEllipse(glow, card.Right - 22f, card.Y + 8f, 14f, 14f);
                            using (var dot = new SolidBrush(accent))
                                g.FillEllipse(dot, card.Right - 19f, card.Y + 11f, 8f, 8f);
                        }

                        Color pCol = win.IsMinimized ? Color.FromArgb((int)(255 * minAlpha), mainTextCol.R, mainTextCol.G, mainTextCol.B) : mainTextCol;
                        float textTop = style.showAppIcon ? (iconY + iconSz + 5f) : (card.Y + 16f);
                        float textH = Math.Max(22f, card.Bottom - textTop - (style.showFooterScreen || style.showSlotTag ? 20f : 8f));
                        using (var pf = new Font(fontFam, 11.5f * scale, FontStyle.Bold))
                        using (var pb = new SolidBrush(pCol))
                        {
                            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near, Trimming = StringTrimming.EllipsisWord };
                            g.DrawString(win.PrimaryLine, pf, pb, new RectangleF(innerX, textTop, innerW, textH), sf);
                        }
                    }
                    else
                    {
                        bool showHeader = (layout == "standard" || layout == "split_badge") && (style.showAppIcon || style.showAppBadge || style.showFocusDot);
                        float iconSz = Math.Max(16f, Math.Min(28f, style.iconSize));
                        float headerH = showHeader ? Math.Max(32f, iconSz + 10f) : 6f;

                        if (showHeader)
                        {
                            int baseHAlpha = (int)(style.headerAlpha * (win.IsMinimized ? 0.5f : (win.IsFocused ? 1.55f : 0.9f)));
                            baseHAlpha = Math.Max(0, Math.Min(140, baseHAlpha));
                            using (var hb = new SolidBrush(Color.FromArgb(baseHAlpha, accent.R, accent.G, accent.B)))
                                g.FillRectangle(hb, card.X, card.Y, card.Width, headerH);

                            if (layout == "split_badge")
                            {
                                using (var sep = new Pen(Color.FromArgb(70, accent.R, accent.G, accent.B), 1f))
                                    g.DrawLine(sep, card.X, card.Y + headerH, card.Right, card.Y + headerH);
                            }

                            float badgeStartX = innerX;
                            if (style.showAppIcon)
                            {
                                float iy = card.Y + (headerH - iconSz) / 2f;
                                if (appIcon != null) DrawAppIcon(g, appIcon, innerX, iy, iconSz, win.IsMinimized, minAlpha);
                                else DrawMonogramBadge(g, badgeText, accent, innerX, iy, iconSz);
                                badgeStartX += iconSz + 5f;
                            }

                            if (style.showAppBadge)
                            {
                                Color bCol = win.IsMinimized
                                    ? Color.FromArgb((int)(220 * minAlpha), mainTextCol.R, mainTextCol.G, mainTextCol.B)
                                    : (win.IsFocused ? mainTextCol : Color.FromArgb(225, mainTextCol.R, mainTextCol.G, mainTextCol.B));
                                float badgeW = Math.Max(20f, card.Right - badgeStartX - (style.showFocusDot ? 22f : 8f));
                                using (var bf = new Font(fontFam, 9.5f * scale, FontStyle.Bold))
                                using (var bb = new SolidBrush(bCol))
                                {
                                    var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap, LineAlignment = StringAlignment.Center };
                                    g.DrawString(badgeText, bf, bb, new RectangleF(badgeStartX, card.Y + 2f, badgeW, headerH - 4f), sf);
                                }
                            }

                            if (win.IsFocused && style.showFocusDot)
                            {
                                float dy = card.Y + (headerH - 14f) / 2f;
                                using (var glow = new SolidBrush(Color.FromArgb(95, accent.R, accent.G, accent.B)))
                                    g.FillEllipse(glow, card.Right - 22f, dy, 14f, 14f);
                                using (var dot = new SolidBrush(accent))
                                    g.FillEllipse(dot, card.Right - 19f, dy + 3f, 8f, 8f);
                            }
                            else if (win.IsMinimized && style.showFocusDot)
                            {
                                float my = card.Y + headerH / 2f;
                                using (var mp = new Pen(Color.FromArgb(155, 160, 170, 185), 2.2f))
                                    g.DrawLine(mp, card.Right - 20f, my, card.Right - 9f, my);
                            }
                        }

                        Color pCol = win.IsMinimized
                            ? Color.FromArgb((int)(255 * minAlpha), mainTextCol.R, mainTextCol.G, mainTextCol.B)
                            : mainTextCol;

                        bool hasSecondary = style.showSecondaryLine && !string.IsNullOrWhiteSpace(win.SecondaryLine);
                        float footerReserve = (style.showFooterScreen || style.showSlotTag) ? 20f : 6f;
                        float bodyTop = card.Y + headerH + 5f;
                        float bodyH = Math.Max(24f, card.Bottom - bodyTop - footerReserve);

                        RectangleF primaryRect = hasSecondary
                            ? new RectangleF(innerX, bodyTop, innerW, bodyH * 0.66f)
                            : new RectangleF(innerX, bodyTop, innerW, bodyH);

                        float baseSize = win.PrimaryLine.Length <= 14 ? 13.5f : (win.PrimaryLine.Length <= 26 ? 11.8f : 10.5f);
                        if (layout == "compact") baseSize += 1.2f;

                        using (var pf = new Font(fontFam, baseSize * scale, FontStyle.Bold))
                        using (var pb = new SolidBrush(pCol))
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
                            Color sCol = win.IsMinimized
                                ? Color.FromArgb((int)(180 * minAlpha), secTextCol.R, secTextCol.G, secTextCol.B)
                                : secTextCol;
                            using (var sfFont = new Font(fontFam, 8.8f * scale, FontStyle.Regular))
                            using (var sb = new SolidBrush(sCol))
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

                    if (style.showFooterScreen || style.showSlotTag)
                    {
                        string footerText = style.showFooterScreen && style.showSlotTag
                            ? ("Scr " + screenNum + " · " + slotTag)
                            : (style.showFooterScreen ? ("Screen " + screenNum) : slotTag);

                        using (var tagFont = new Font(fontFam, 8f, FontStyle.Bold))
                        using (var tagBrush = new SolidBrush(Color.FromArgb(win.IsFocused ? 225 : 140, accent.R, accent.G, accent.B)))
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

                if (win.IsFocused)
                {
                    DrawCardBorder(g, card, radius, accent, borderW, style.keyBorderStyle, true, false, style.focusGlow);
                }
                else if (win.IsTopVisibleOnDisplay)
                {
                    DrawCardBorder(g, card, radius, Color.FromArgb(125, 220, 230, 245), Math.Min(borderW, 2.5f), style.keyBorderStyle, false, false, false);
                }
                else if (win.IsMinimized)
                {
                    DrawCardBorder(g, card, radius, Color.FromArgb(65, 130, 140, 155), 1.5f, style.keyBorderStyle, false, true, false);
                }
                else
                {
                    DrawCardBorder(g, card, radius, Color.FromArgb(60, 100, 115, 135), 1.5f, style.keyBorderStyle, false, false, false);
                }

                return BitmapToDataUri(bmp);
            }
        }

        private static void DrawMonogramBadge(Graphics g, string text, Color accent, float x, float y, float size)
        {
            string ch = string.IsNullOrWhiteSpace(text) ? "W" : text.Substring(0, Math.Min(2, text.Length)).ToUpperInvariant();
            using (var bg = new SolidBrush(Color.FromArgb(55, accent.R, accent.G, accent.B)))
            using (var path = CreateRoundedPath(x, y, size, size, 5f))
                g.FillPath(bg, path);
            using (var f = new Font("Segoe UI", Math.Max(7.5f, size * 0.36f), FontStyle.Bold))
            using (var br = new SolidBrush(accent))
            {
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(ch, f, br, new RectangleF(x, y, size, size), sf);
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

        internal static string RenderCloseWindowDataUri(string customAccentHex)
        {
            var cfg = ConfigService.Current;
            float inset = Math.Max(4f, Math.Min(18f, cfg.keySafeInset));
            float radius = Math.Max(4f, Math.Min(26f, cfg.keyRadius));
            Color accent = ParseHex(customAccentHex, Color.FromArgb(255, 225, 29, 72));
            Color baseBg = ParseHex(cfg.keyBgHex, Color.FromArgb(255, 17, 21, 30));

            using (var bmp = new Bitmap(144, 144, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Black);
                var rect = new RectangleF(inset, inset, 144f - inset * 2f, 144f - inset * 2f);
                FillCardBackground(g, rect, radius, baseBg, accent, "tinted");
                DrawCardBorder(g, rect, radius, accent, Math.Max(2.5f, cfg.keyBorderWidth), "full", true, false, cfg.focusGlow);

                // Bold crisp X mark
                float cx = 72f, cy = 62f, arm = 22f;
                using (var xPen = new Pen(Color.White, 7f))
                {
                    xPen.StartCap = LineCap.Round;
                    xPen.EndCap = LineCap.Round;
                    g.DrawLine(xPen, cx - arm, cy - arm, cx + arm, cy + arm);
                    g.DrawLine(xPen, cx + arm, cy - arm, cx - arm, cy + arm);
                }

                using (var f = new Font("Segoe UI", 10.5f, FontStyle.Bold))
                using (var br = new SolidBrush(accent))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString("ALT + F4", f, br, new RectangleF(inset, 96, rect.Width, 24), sf);
                }
                return BitmapToDataUri(bmp);
            }
        }

        internal static string RenderMinimizeWindowDataUri(string customAccentHex)
        {
            var cfg = ConfigService.Current;
            float inset = Math.Max(4f, Math.Min(18f, cfg.keySafeInset));
            float radius = Math.Max(4f, Math.Min(26f, cfg.keyRadius));
            Color accent = ParseHex(customAccentHex, ParseHex(cfg.rightAccentHex, Color.FromArgb(255, 251, 191, 36)));
            Color baseBg = ParseHex(cfg.keyBgHex, Color.FromArgb(255, 17, 21, 30));

            using (var bmp = new Bitmap(144, 144, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Black);
                var rect = new RectangleF(inset, inset, 144f - inset * 2f, 144f - inset * 2f);
                FillCardBackground(g, rect, radius, baseBg, accent, "gradient");
                DrawCardBorder(g, rect, radius, Color.FromArgb(180, accent.R, accent.G, accent.B), Math.Max(2f, cfg.keyBorderWidth - 1f), "full", false, false, false);

                using (var mPen = new Pen(Color.White, 7f))
                {
                    mPen.StartCap = LineCap.Round;
                    mPen.EndCap = LineCap.Round;
                    g.DrawLine(mPen, 48f, 68f, 96f, 68f);
                }

                using (var f = new Font("Segoe UI", 10f, FontStyle.Bold))
                using (var br = new SolidBrush(accent))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString("MINIMIZE", f, br, new RectangleF(inset, 96, rect.Width, 24), sf);
                }
                return BitmapToDataUri(bmp);
            }
        }

        internal static string RenderStripCycleDataUri(int screenNum, string customAccentHex)
        {
            var cfg = ConfigService.Current;
            float inset = Math.Max(4f, Math.Min(18f, cfg.keySafeInset));
            float radius = Math.Max(4f, Math.Min(26f, cfg.keyRadius));
            Color defaultAcc = screenNum == 2
                ? ParseHex(cfg.leftAccentHex, Color.FromArgb(255, 34, 211, 238))
                : (screenNum == 3
                    ? ParseHex(cfg.rightAccentHex, Color.FromArgb(255, 251, 191, 36))
                    : ParseHex(cfg.midAccentHex, Color.FromArgb(255, 59, 130, 246)));
            Color accent = ParseHex(customAccentHex, defaultAcc);
            Color baseBg = ParseHex(cfg.keyBgHex, Color.FromArgb(255, 17, 21, 30));

            using (var bmp = new Bitmap(144, 144, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Black);
                var rect = new RectangleF(inset, inset, 144f - inset * 2f, 144f - inset * 2f);
                FillCardBackground(g, rect, radius, baseBg, accent, "radial_glow");
                DrawCardBorder(g, rect, radius, accent, Math.Max(2.5f, cfg.keyBorderWidth), "full", true, false, cfg.focusGlow);

                using (var topFont = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                using (var topBr = new SolidBrush(Color.FromArgb(200, 226, 232, 240)))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString("STRIP MODE", topFont, topBr, new RectangleF(inset, inset + 12, rect.Width, 18), sf);
                }

                using (var bigFont = new Font("Segoe UI", 26f, FontStyle.Bold))
                using (var bigBr = new SolidBrush(Color.White))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString("SCR " + screenNum, bigFont, bigBr, new RectangleF(inset, 44, rect.Width, 48), sf);
                }

                using (var subFont = new Font("Segoe UI", 9f, FontStyle.Bold))
                using (var subBr = new SolidBrush(accent))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString("TAP TO SWITCH", subFont, subBr, new RectangleF(inset, 98, rect.Width, 22), sf);
                }
                return BitmapToDataUri(bmp);
            }
        }

        private static readonly Dictionary<string, Bitmap> FaviconBmpCache = new Dictionary<string, Bitmap>();

        private static Bitmap DecodeFaviconBitmap(string dataUri)
        {
            if (string.IsNullOrEmpty(dataUri)) return null;
            Bitmap cached;
            if (FaviconBmpCache.TryGetValue(dataUri, out cached)) return cached;
            try
            {
                int comma = dataUri.IndexOf(',');
                if (comma <= 0) return null;
                byte[] bytes = Convert.FromBase64String(dataUri.Substring(comma + 1));
                using (var ms = new MemoryStream(bytes))
                using (var raw = Image.FromStream(ms))
                {
                    var bmp = new Bitmap(28, 28);
                    using (var g = Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.DrawImage(raw, 0, 0, 28, 28);
                    }
                    if (FaviconBmpCache.Count > 120) FaviconBmpCache.Clear();
                    FaviconBmpCache[dataUri] = bmp;
                    return bmp;
                }
            }
            catch
            {
                return null;
            }
        }

        private static Color ParseBraveGroupColor(string name)
        {
            switch ((name ?? "grey").ToLowerInvariant())
            {
                case "blue": return ColorTranslator.FromHtml("#60A5FA");
                case "red": return ColorTranslator.FromHtml("#F43F5E");
                case "yellow": return ColorTranslator.FromHtml("#FBBF24");
                case "green": return ColorTranslator.FromHtml("#34D399");
                case "pink": return ColorTranslator.FromHtml("#F472B6");
                case "purple": return ColorTranslator.FromHtml("#A78BFA");
                case "cyan": return ColorTranslator.FromHtml("#22D3EE");
                case "orange": return ColorTranslator.FromHtml("#FB923C");
                default: return ColorTranslator.FromHtml("#94A3B8");
            }
        }

        internal static string RenderBraveKeyDataUri(SlotContext sc, BraveTabInfo tab, BraveGroupInfo group, BraveWorkspace ws)
        {
            var cfg = ConfigService.Current;
            int inset = Math.Max(0, Math.Min(16, cfg.keySafeInset));
            var rect = new RectangleF(inset, inset, 144 - inset * 2, 144 - inset * 2);
            float radius = Math.Max(4f, Math.Min(24f, cfg.keyRadius));
            string role = sc.BraveRole ?? "brave_tab";

            Color baseBg = ParseHex(cfg.keyBgHex, Color.FromArgb(17, 21, 30));
            Color focusBg = ParseHex(cfg.keyFocusBgHex, Color.FromArgb(24, 34, 53));
            Color textCol = ParseHex(cfg.textHex, Color.FromArgb(245, 248, 252));
            Color mutedCol = ParseHex(cfg.secondaryTextHex, Color.FromArgb(160, 180, 205));
            Color cyan = ParseHex(sc.CustomAccentHex, Color.FromArgb(34, 211, 238));
            Color crimson = Color.FromArgb(225, 29, 72);
            Color green = Color.FromArgb(52, 211, 153);
            Color amber = Color.FromArgb(251, 191, 36);
            Color braveOrange = Color.FromArgb(251, 84, 43);

            using (var bmp = new Bitmap(144, 144))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Black);

                if (!BraveBridge.IsConnected)
                {
                    FillCardBackground(g, rect, radius, baseBg, braveOrange, "solid");
                    DrawCardBorder(g, rect, radius, Color.FromArgb(80, braveOrange.R, braveOrange.G, braveOrange.B), 2.5f, "full", false, true, false);
                    using (var fTop = new Font("Segoe UI", 10f, FontStyle.Bold))
                    using (var fSub = new Font("Segoe UI", 8.5f, FontStyle.Regular))
                    using (var bTop = new SolidBrush(braveOrange))
                    using (var bSub = new SolidBrush(mutedCol))
                    {
                        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                        g.DrawString("BRAVE", fTop, bTop, new RectangleF(rect.X, rect.Y + 26, rect.Width, 24), sf);
                        g.DrawString("OFFLINE", fSub, bSub, new RectangleF(rect.X, rect.Y + 54, rect.Width, 24), sf);
                        g.DrawString("EXT", fSub, bSub, new RectangleF(rect.X, rect.Y + 80, rect.Width, 20), sf);
                    }
                    return BitmapToDataUri(bmp);
                }

                // Utility / Special Brave Roles
                if (role == "brave_close_tab" || role == "brave_mute_active" || role == "brave_pin_tab" ||
                    role == "brave_new_tab" || role == "brave_nav" || role == "brave_media_ctrl" ||
                    role == "brave_cycle_group" || role == "brave_workspace" || role == "brave_panic_hide" ||
                    role == "brave_privacy_toggle")
                {
                    Color accent = cyan;
                    string bigLabel = "BRAVE";
                    string topTag = "BRAVE";
                    string subLabel = "";
                    bool highlight = false;

                    if (role == "brave_close_tab")
                    {
                        accent = ParseHex(sc.CustomAccentHex, crimson);
                        topTag = "CLOSE TAB";
                        bigLabel = "× TAB";
                        subLabel = tab != null ? (tab.domain ?? "") : "2× UNDO";
                    }
                    else if (role == "brave_mute_active")
                    {
                        int aud = BraveBridge.GetAudibleCount();
                        bool isMuted = tab != null && tab.muted;
                        accent = isMuted ? crimson : (aud > 0 ? green : cyan);
                        highlight = aud > 0;
                        topTag = "AUDIO";
                        bigLabel = isMuted ? "MUTED" : (aud > 0 ? ("LIVE (" + aud + ")") : "MUTE");
                        subLabel = "2× MUTE ALL";
                    }
                    else if (role == "brave_pin_tab")
                    {
                        bool pinned = tab != null && tab.pinned;
                        accent = pinned ? amber : cyan;
                        highlight = pinned;
                        topTag = "TAB PIN";
                        bigLabel = pinned ? "PINNED" : "PIN";
                        subLabel = tab != null ? (tab.domain ?? "") : "2× DUP";
                    }
                    else if (role == "brave_new_tab")
                    {
                        accent = ParseHex(sc.CustomAccentHex, cyan);
                        topTag = "BRAVE";
                        bigLabel = "+ TAB";
                        subLabel = string.IsNullOrWhiteSpace(sc.BraveTarget) ? "NEW TAB" : sc.BraveTarget;
                    }
                    else if (role == "brave_nav")
                    {
                        string mode = string.IsNullOrWhiteSpace(sc.BraveTarget) ? "RELOAD" : sc.BraveTarget.ToUpperInvariant();
                        accent = ParseHex(sc.CustomAccentHex, cyan);
                        topTag = "NAV";
                        bigLabel = mode == "BACK" ? "← BACK" : (mode == "FORWARD" ? "FWD →" : "↻ RELOAD");
                        subLabel = tab != null ? (tab.domain ?? "") : "";
                    }
                    else if (role == "brave_media_ctrl")
                    {
                        int aud = BraveBridge.GetAudibleCount();
                        accent = aud > 0 ? green : cyan;
                        highlight = aud > 0;
                        topTag = "MEDIA";
                        bigLabel = aud > 0 ? "⏯ LIVE" : "⏯ PLAY";
                        subLabel = "2× +10s";
                    }
                    else if (role == "brave_cycle_group")
                    {
                        accent = group != null ? ParseBraveGroupColor(group.color) : cyan;
                        topTag = "TAB GROUP";
                        bigLabel = group != null && !string.IsNullOrWhiteSpace(group.title) ? group.title : (group != null ? group.color.ToUpperInvariant() : "GROUP");
                        subLabel = group != null ? (BraveBridge.GetGroupTabCount(group.id) + " TABS") : "NO GROUPS";
                        highlight = group != null && !group.collapsed;
                    }
                    else if (role == "brave_workspace")
                    {
                        accent = ws != null ? ParseHex(ws.accentHex, cyan) : cyan;
                        topTag = "WORKSPACE";
                        bigLabel = ws != null && !string.IsNullOrWhiteSpace(ws.name) ? ws.name : "SET";
                        subLabel = ws != null && ws.urls != null ? (ws.urls.Count + " TABS") : "CONFIGURE";
                    }
                    else if (role == "brave_panic_hide")
                    {
                        bool exp = BraveBridge.SensitiveExposed;
                        accent = exp ? crimson : green;
                        highlight = exp;
                        topTag = "OBS SHIELD";
                        bigLabel = exp ? "HIDE NOW" : "SAFE";
                        subLabel = cfg.braveObsSafeMode ? "SAFE MODE ON" : "HOLD: SAFE MODE";
                    }
                    else if (role == "brave_privacy_toggle")
                    {
                        string inc = (cfg.braveIncognitoMode ?? "hide").ToUpperInvariant();
                        accent = inc == "HIDE" ? green : (inc == "MASK" ? amber : crimson);
                        topTag = "INCOGNITO";
                        bigLabel = inc;
                        subLabel = "2× HIDE SITE";
                    }

                    FillCardBackground(g, rect, radius, highlight ? focusBg : baseBg, accent, cfg.keyBgStyle);
                    DrawCardBorder(g, rect, radius, accent, highlight ? Math.Max(3f, cfg.keyBorderWidth) : 2.5f, cfg.keyBorderStyle, highlight, false, cfg.focusGlow);

                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
                    using (var fTag = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                    using (var fBig = new Font("Segoe UI", 14f, FontStyle.Bold))
                    using (var fSub = new Font("Segoe UI", 8.5f, FontStyle.Regular))
                    using (var bTag = new SolidBrush(accent))
                    using (var bBig = new SolidBrush(textCol))
                    using (var bSub = new SolidBrush(mutedCol))
                    {
                        g.DrawString(topTag, fTag, bTag, new RectangleF(rect.X + 4, rect.Y + 12, rect.Width - 8, 18), sf);
                        g.DrawString(bigLabel, fBig, bBig, new RectangleF(rect.X + 6, rect.Y + 38, rect.Width - 12, 46), sf);
                        if (!string.IsNullOrEmpty(subLabel))
                            g.DrawString(subLabel, fSub, bSub, new RectangleF(rect.X + 6, rect.Bottom - 26, rect.Width - 12, 18), sf);
                    }
                    return BitmapToDataUri(bmp);
                }

                // Live Tab Card: brave_tab / brave_audible_tab
                if (tab == null)
                {
                    FillCardBackground(g, rect, radius, baseBg, braveOrange, "solid");
                    DrawCardBorder(g, rect, radius, Color.FromArgb(50, mutedCol.R, mutedCol.G, mutedCol.B), 2f, "full", false, true, false);
                    using (var f = new Font("Segoe UI", 9.5f, FontStyle.Bold))
                    using (var br = new SolidBrush(mutedCol))
                    {
                        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                        string emptyTxt = role == "brave_audible_tab" ? "NO AUDIO" : (string.IsNullOrWhiteSpace(sc.BraveTarget) ? ("TAB " + (sc.SlotIndex + 1)) : sc.BraveTarget);
                        g.DrawString(emptyTxt, f, br, rect, sf);
                    }
                    return BitmapToDataUri(bmp);
                }

                Color tabAccent = tab.audible ? green : (tab.muted ? crimson : (tab.active ? cyan : ParseHex(sc.CustomAccentHex, braveOrange)));
                FillCardBackground(g, rect, radius, tab.active ? focusBg : baseBg, tabAccent, cfg.keyBgStyle);
                DrawCardBorder(g, rect, radius, tabAccent, tab.active ? Math.Max(3.5f, cfg.keyBorderWidth) : 2.2f, cfg.keyBorderStyle, tab.active, false, cfg.focusGlow);

                // Header area with Favicon / Monogram / Text-only
                string favMode = (cfg.braveFaviconMode ?? "real").ToLowerInvariant();
                float headerX = rect.X + 10;
                float headerY = rect.Y + 10;

                if (favMode != "text")
                {
                    Bitmap favBmp = favMode == "real" ? DecodeFaviconBitmap(tab.favIconDataUrl) : null;
                    if (favBmp != null)
                    {
                        g.DrawImage(favBmp, headerX, headerY, 24, 24);
                    }
                    else
                    {
                        string mono = !string.IsNullOrEmpty(tab.domain) ? tab.domain.Substring(0, 1).ToUpperInvariant() : "B";
                        using (var br = new SolidBrush(Color.FromArgb(65, tabAccent.R, tabAccent.G, tabAccent.B)))
                        using (var fM = new Font("Segoe UI", 11f, FontStyle.Bold))
                        using (var bTxt = new SolidBrush(textCol))
                        {
                            g.FillEllipse(br, headerX, headerY, 24, 24);
                            var sfM = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                            g.DrawString(mono, fM, bTxt, new RectangleF(headerX, headerY, 24, 24), sfM);
                        }
                    }
                    headerX += 30;
                }

                // Domain label in header
                using (var fDom = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                using (var bDom = new SolidBrush(mutedCol))
                {
                    var sfDom = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
                    g.DrawString(tab.domain ?? "brave", fDom, bDom, new RectangleF(headerX, headerY + 4, rect.Right - headerX - 20, 18), sfDom);
                }

                // Status dot (audible green / muted crimson / active cyan / pinned amber)
                if (tab.audible || tab.muted || tab.active || tab.pinned)
                {
                    Color dotCol = tab.audible ? green : (tab.muted ? crimson : (tab.active ? cyan : amber));
                    using (var dBr = new SolidBrush(dotCol))
                        g.FillEllipse(dBr, rect.Right - 18, headerY + 6, 9, 9);
                }

                // Main Tab Title (2 lines)
                using (var fTitle = new Font(string.IsNullOrWhiteSpace(cfg.keyFontFamily) ? "Segoe UI" : cfg.keyFontFamily, 10.5f, FontStyle.Bold))
                using (var bTitle = new SolidBrush(textCol))
                {
                    var sfTitle = new StringFormat { Trimming = StringTrimming.EllipsisCharacter };
                    g.DrawString(tab.title ?? "Tab", fTitle, bTitle, new RectangleF(rect.X + 10, rect.Y + 42, rect.Width - 20, 56), sfTitle);
                }

                // Footer badges
                string footer = tab.audible ? "🔊 AUDIO" : (tab.muted ? "🔇 MUTED" : (tab.pinned ? "📌 PINNED" : (tab.active ? "ACTIVE" : "BRAVE")));
                using (var fFoot = new Font("Segoe UI", 8f, FontStyle.Bold))
                using (var bFoot = new SolidBrush(tabAccent))
                {
                    var sfFoot = new StringFormat { Alignment = StringAlignment.Far };
                    g.DrawString(footer, fFoot, bFoot, new RectangleF(rect.X + 8, rect.Bottom - 22, rect.Width - 16, 16), sfFoot);
                }

                return BitmapToDataUri(bmp);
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
