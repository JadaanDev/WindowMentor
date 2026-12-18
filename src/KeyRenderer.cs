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

        internal static string RenderThrowPairDataUri(int fromNum, int toNum, bool fgOnTo, string customAccentHex)
        {
            var cfg = ConfigService.Current;
            float radius = Math.Max(2, Math.Min(28, cfg.keyRadius));
            float borderW = Math.Max(1.5f, Math.Min(9f, cfg.keyBorderWidth));
            Color rightCol = ParseHex(customAccentHex, ParseHex(cfg.rightAccentHex, Color.FromArgb(255, 251, 191, 36)));
            Color backCol = ParseHex(cfg.midAccentHex, Color.FromArgb(255, 96, 165, 250));
            Color accent = fgOnTo ? backCol : rightCol;

            using (var bmp = new Bitmap(144, 144, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(fgOnTo ? Color.FromArgb(255, 22, 34, 48) : Color.FromArgb(255, 24, 22, 18));

                using (var bp = new Pen(fgOnTo ? accent : Color.FromArgb(165, accent.R, accent.G, accent.B), fgOnTo ? borderW : Math.Max(2f, borderW - 1.5f)))
                    DrawRoundedRect(g, bp, 3, 3, 138, 138, radius);

                string bigText = fgOnTo ? (toNum + " → " + fromNum) : (fromNum + " → " + toNum);
                string subText = fgOnTo ? ("TO SCR " + fromNum) : ("TO SCR " + toNum);

                using (var bigFont = new Font("Segoe UI", 25, FontStyle.Bold))
                using (var bigBrush = new SolidBrush(fgOnTo ? Color.White : accent))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString(bigText, bigFont, bigBrush, new RectangleF(4, 24, 136, 56), sf);
                }
                using (var subFont = new Font("Segoe UI", 12, FontStyle.Bold))
                using (var subBrush = new SolidBrush(fgOnTo ? accent : Color.FromArgb(230, 240, 244, 250)))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString(subText, subFont, subBrush, new RectangleF(4, 86, 136, 30), sf);
                }
                using (var hintFont = new Font("Segoe UI", 8.5f, FontStyle.Regular))
                using (var hintBrush = new SolidBrush(Color.FromArgb(135, 190, 200, 215)))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString("KEEP SIZE", hintFont, hintBrush, new RectangleF(4, 115, 136, 18), sf);
                }
                return BitmapToDataUri(bmp);
            }
        }

        internal static string RenderThrowButtonDataUri(string throwMode, bool fgOnRight)
        {
            var cfg = ConfigService.Current;
            Color leftCol = ParseHex(cfg.leftAccentHex, Color.FromArgb(255, 34, 211, 238));
            Color midCol = ParseHex(cfg.midAccentHex, Color.FromArgb(255, 96, 165, 250));
            Color rightCol = ParseHex(cfg.rightAccentHex, Color.FromArgb(255, 251, 191, 36));
            float radius = Math.Max(2, Math.Min(28, cfg.keyRadius));
            float borderW = Math.Max(1.5f, Math.Min(9f, cfg.keyBorderWidth));

            using (var bmp = new Bitmap(144, 144, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                bool isMid = throwMode == "mid_right";
                Color accent;
                string bigText;
                string subText;

                if (fgOnRight)
                {
                    accent = isMid ? midCol : leftCol;
                    bigText = isMid ? "3 → 1" : "3 → 2";
                    subText = isMid ? "TO MID" : "TO LEFT";
                }
                else
                {
                    accent = rightCol;
                    bigText = isMid ? "1 → 3" : "2 → 3";
                    subText = "TO RIGHT";
                }

                g.Clear(fgOnRight ? Color.FromArgb(255, 22, 34, 48) : Color.FromArgb(255, 24, 22, 18));

                using (var bp = new Pen(fgOnRight ? accent : Color.FromArgb(165, accent.R, accent.G, accent.B), fgOnRight ? borderW : Math.Max(2f, borderW - 1.5f)))
                {
                    DrawRoundedRect(g, bp, 3, 3, 138, 138, radius);
                }

                using (var bigFont = new Font("Segoe UI", 26, FontStyle.Bold))
                using (var bigBrush = new SolidBrush(fgOnRight ? Color.White : accent))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString(bigText, bigFont, bigBrush, new RectangleF(4, 24, 136, 56), sf);
                }

                using (var subFont = new Font("Segoe UI", 12, FontStyle.Bold))
                using (var subBrush = new SolidBrush(fgOnRight ? accent : Color.FromArgb(230, 240, 244, 250)))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString(subText, subFont, subBrush, new RectangleF(4, 86, 136, 30), sf);
                }

                using (var hintFont = new Font("Segoe UI", 8.5f, FontStyle.Regular))
                using (var hintBrush = new SolidBrush(Color.FromArgb(135, 190, 200, 215)))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString("KEEP SIZE", hintFont, hintBrush, new RectangleF(4, 115, 136, 18), sf);
                }

                return BitmapToDataUri(bmp);
            }
        }

        internal static string RenderMaximizeToggleDataUri(bool isMaximized)
        {
            using (var bmp = new Bitmap(144, 144, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                Color accent = isMaximized
                    ? Color.FromArgb(255, 56, 189, 248)
                    : Color.FromArgb(255, 148, 163, 184);

                g.Clear(isMaximized ? Color.FromArgb(255, 22, 34, 48) : Color.FromArgb(255, 18, 20, 26));

                using (var framePen = new Pen(accent, 4))
                {
                    DrawRoundedRect(g, framePen, 28, 22, 88, 66, 8);
                }

                if (isMaximized)
                {
                    using (var fill = new SolidBrush(Color.FromArgb(190, 56, 189, 248)))
                        g.FillRectangle(fill, 36, 30, 72, 50);
                    using (var fp = new Pen(accent, 4.5f))
                        DrawRoundedRect(g, fp, 3, 3, 138, 138, 14);
                }
                else
                {
                    using (var fill = new SolidBrush(Color.FromArgb(180, 226, 232, 240)))
                        g.FillRectangle(fill, 46, 36, 52, 38);
                    using (var bp = new Pen(Color.FromArgb(65, 148, 163, 184), 2))
                        DrawRoundedRect(g, bp, 2, 2, 140, 140, 14);
                }

                using (var f = new Font("Segoe UI", 12, FontStyle.Bold))
                using (var tb = new SolidBrush(isMaximized ? Color.White : Color.FromArgb(215, 210, 220, 235)))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString(isMaximized ? "100% MAX" : "MAXIMIZE", f, tb, new RectangleF(6, 98, 132, 30), sf);
                }

                return BitmapToDataUri(bmp);
            }
        }

        internal static string RenderKeyImageDataUri(SlotContext sc, WindowInfo win, int screenNum)
        {
            var cfg = ConfigService.Current;
            float radius = Math.Max(2, Math.Min(28, cfg.keyRadius));
            float borderW = Math.Max(1.5f, Math.Min(9f, cfg.keyBorderWidth));
            Color customBg = ParseHex(cfg.keyBgHex, Color.FromArgb(255, 20, 23, 29));

            using (var bmp = new Bitmap(144, 144, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;

                Color defaultAccent = screenNum == 2
                    ? ParseHex(cfg.leftAccentHex, Color.FromArgb(255, 34, 211, 238))
                    : (screenNum == 3
                        ? ParseHex(cfg.rightAccentHex, Color.FromArgb(255, 251, 191, 36))
                        : ParseHex(cfg.midAccentHex, Color.FromArgb(255, 96, 165, 250)));
                Color accent = ParseHex(sc.CustomAccentHex, defaultAccent);

                string slotTag = (sc.IsStable ? "S" : "R") + (sc.SlotIndex + 1);

                if (win == null)
                {
                    g.Clear(Color.FromArgb(255, 16, 18, 23));
                    using (var p = new Pen(Color.FromArgb(45, accent.R, accent.G, accent.B), 2))
                        DrawRoundedRect(g, p, 4, 4, 136, 136, radius);
                    using (var f = new Font("Segoe UI", 10.5f, FontStyle.Regular))
                    using (var b = new SolidBrush(Color.FromArgb(75, 180, 190, 205)))
                    {
                        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                        g.DrawString("Scr " + screenNum + " · " + slotTag, f, b, new RectangleF(0, 0, 144, 144), sf);
                    }
                    return BitmapToDataUri(bmp);
                }

                Color bgColor;
                if (win.IsFocused) bgColor = Color.FromArgb(255, 26, 36, 52);
                else if (win.IsMinimized) bgColor = Color.FromArgb(255, 15, 17, 21);
                else if (win.IsTopVisibleOnDisplay) bgColor = customBg;
                else bgColor = customBg;

                g.Clear(bgColor);

                int headerAlpha = win.IsMinimized ? 18 : (win.IsFocused ? 55 : 28);
                using (var hb = new SolidBrush(Color.FromArgb(headerAlpha, accent.R, accent.G, accent.B)))
                    g.FillRectangle(hb, 0, 0, 144, 42);

                Bitmap appIcon = GetCachedAppIcon(win.Hwnd, win.ExePath);
                if (appIcon != null)
                {
                    if (win.IsMinimized)
                    {
                        using (var ia = new ImageAttributes())
                        {
                            ia.SetColorMatrix(new ColorMatrix { Matrix33 = 0.45f });
                            g.DrawImage(appIcon, new Rectangle(12, 9, 24, 24), 0, 0, appIcon.Width, appIcon.Height, GraphicsUnit.Pixel, ia);
                        }
                    }
                    else
                    {
                        g.DrawImage(appIcon, 12, 9, 24, 24);
                    }
                }

                Color badgeColor = win.IsMinimized
                    ? Color.FromArgb(140, 165, 175, 190)
                    : (win.IsFocused ? Color.White : Color.FromArgb(220, 195, 210, 230));
                using (var bf = new Font("Segoe UI", 10.5f, FontStyle.Bold))
                using (var bb = new SolidBrush(badgeColor))
                {
                    var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
                    g.DrawString(win.AppBadge, bf, bb, new RectangleF(41, 11, 78, 22), sf);
                }

                if (win.IsFocused)
                {
                    using (var glow = new SolidBrush(Color.FromArgb(90, accent.R, accent.G, accent.B)))
                        g.FillEllipse(glow, 118, 10, 18, 18);
                    using (var dot = new SolidBrush(accent))
                        g.FillEllipse(dot, 122, 14, 10, 10);
                }
                else if (win.IsMinimized)
                {
                    using (var mp = new Pen(Color.FromArgb(150, 160, 170, 185), 2.5f))
                        g.DrawLine(mp, 121, 21, 133, 21);
                }

                Color primaryColor = win.IsMinimized
                    ? Color.FromArgb(145, 185, 195, 210)
                    : Color.FromArgb(255, 245, 248, 252);

                bool hasSecondary = !string.IsNullOrWhiteSpace(win.SecondaryLine);
                RectangleF primaryRect = hasSecondary
                    ? new RectangleF(10, 48, 124, 46)
                    : new RectangleF(10, 48, 124, 72);

                float primaryFontSize = win.PrimaryLine.Length <= 14 ? 14.5f : (win.PrimaryLine.Length <= 26 ? 12.5f : 11.2f);
                using (var pf = new Font("Segoe UI", primaryFontSize, FontStyle.Bold))
                using (var pb = new SolidBrush(primaryColor))
                {
                    var sf = new StringFormat
                    {
                        Alignment = StringAlignment.Near,
                        LineAlignment = StringAlignment.Near,
                        Trimming = StringTrimming.EllipsisWord
                    };
                    g.DrawString(win.PrimaryLine, pf, pb, primaryRect, sf);
                }

                if (hasSecondary)
                {
                    Color secColor = win.IsMinimized
                        ? Color.FromArgb(110, 150, 165, 180)
                        : Color.FromArgb(185, 160, 180, 205);
                    using (var sfFont = new Font("Segoe UI", 9.5f, FontStyle.Regular))
                    using (var sb = new SolidBrush(secColor))
                    {
                        var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
                        g.DrawString(win.SecondaryLine, sfFont, sb, new RectangleF(10, 96, 124, 20), sf);
                    }
                }

                if (cfg.showFooterScreen)
                {
                    string screenFooter = "Screen " + screenNum;
                    using (var tagFont = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                    using (var tagBrush = new SolidBrush(Color.FromArgb(win.IsFocused ? 210 : 125, accent.R, accent.G, accent.B)))
                    {
                        var sf = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Far };
                        g.DrawString(screenFooter, tagFont, tagBrush, new RectangleF(10, 118, 124, 18), sf);
                    }
                }

                if (win.IsFocused)
                {
                    using (var fp = new Pen(accent, borderW))
                        DrawRoundedRect(g, fp, 3, 3, 138, 138, radius);
                }
                else if (win.IsTopVisibleOnDisplay)
                {
                    using (var tp = new Pen(Color.FromArgb(120, 220, 230, 245), 2.5f))
                        DrawRoundedRect(g, tp, 2, 2, 140, 140, radius);
                }
                else if (win.IsMinimized)
                {
                    using (var mp = new Pen(Color.FromArgb(55, 130, 140, 155), 1.5f))
                    {
                        mp.DashStyle = DashStyle.Dash;
                        DrawRoundedRect(g, mp, 2, 2, 140, 140, radius);
                    }
                }
                else
                {
                    using (var bp = new Pen(Color.FromArgb(55, 100, 115, 135), 1.5f))
                        DrawRoundedRect(g, bp, 2, 2, 140, 140, radius);
                }

                return BitmapToDataUri(bmp);
            }
        }

        private static void DrawRoundedRect(Graphics g, Pen pen, float x, float y, float w, float h, float r)
        {
            using (var path = new GraphicsPath())
            {
                float d = r * 2;
                path.AddArc(x, y, d, d, 180, 90);
                path.AddArc(x + w - d, y, d, d, 270, 90);
                path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
                path.AddArc(x, y + h - d, d, d, 90, 90);
                path.CloseFigure();
                g.DrawPath(pen, path);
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
