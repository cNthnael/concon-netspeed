using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using ConCon.Core;

namespace ConCon.Rendering
{
    internal static class ReadoutTextRenderer
    {
        private const string ArrowUp = "\u2191";
        private const string ArrowDown = "\u2193";

        private static readonly StringFormat MeasureFormat = new StringFormat(StringFormatFlags.NoWrap);
        private static readonly StringFormat LeftFormat = CreateAlignedFormat(StringAlignment.Near);
        private static readonly StringFormat RightFormat = CreateAlignedFormat(StringAlignment.Far);

        private static Bitmap _measureBitmap;
        private static Graphics _measureGraphics;

        private static Color _cachedTextColor;
        private static SolidBrush _cachedTextBrush;
        private static Color _cachedUpColor;
        private static SolidBrush _cachedUpBrush;
        private static Color _cachedDownColor;
        private static SolidBrush _cachedDownBrush;

        private static StringFormat CreateAlignedFormat(StringAlignment alignment)
        {
            StringFormat fmt = new StringFormat(StringFormatFlags.NoWrap);
            fmt.Alignment = alignment;
            fmt.LineAlignment = StringAlignment.Center;
            fmt.Trimming = StringTrimming.None;
            return fmt;
        }

        public static string GetSampleTextForUnit(SpeedUnit unit)
        {
            switch (unit)
            {
                case SpeedUnit.MBps:
                    return "99.99 MB/s";
                case SpeedUnit.Mbps:
                    return "99.99 Mbps";
                case SpeedUnit.Kbps:
                    return "99999 Kbps";
                case SpeedUnit.KBps:
                default:
                    return "99999 KB/s";
            }
        }

        public static void Measure(
            Font font,
            float dpiScale,
            int barThickness,
            string sampleText,
            string upText,
            string downText,
            out int width,
            out int height,
            out int lineHeight)
        {
            if (_measureBitmap == null)
            {
                _measureBitmap = new Bitmap(1, 1, PixelFormat.Format32bppPArgb);
                _measureGraphics = Graphics.FromImage(_measureBitmap);
                _measureGraphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            }

            SizeF sSample = _measureGraphics.MeasureString(sampleText, font, 1000, MeasureFormat);
            SizeF sUp = _measureGraphics.MeasureString(upText, font, 1000, MeasureFormat);
            SizeF sDown = _measureGraphics.MeasureString(downText, font, 1000, MeasureFormat);
            SizeF sArrow = _measureGraphics.MeasureString(ArrowUp, font, 100, MeasureFormat);

            float valWidth = Math.Max(sSample.Width, Math.Max(sUp.Width, sDown.Width));
            int padX = (int)Math.Ceiling(4 * dpiScale);
            int colGap = (int)Math.Ceiling(2 * dpiScale);

            width = (int)Math.Ceiling(sArrow.Width + colGap + valWidth + padX * 2);
            lineHeight = Math.Max(1, (int)Math.Ceiling(font.GetHeight(_measureGraphics)));
            height = Math.Min(barThickness, Math.Max(lineHeight * 2, (int)Math.Ceiling(lineHeight * 2 + 2 * dpiScale)));
        }

        public static void Draw(
            Graphics g,
            Font font,
            Size widgetSize,
            float dpiScale,
            int lineHeight,
            string upText,
            string downText,
            Color textColor,
            Color upArrowColor,
            Color downArrowColor)
        {
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.SmoothingMode = SmoothingMode.HighQuality;
            // rave was here.

            int padX = (int)Math.Round(5 * dpiScale);
            int safeLineH = Math.Max(1, lineHeight);
            int totalTextHeight = safeLineH * 2;
            int topOffset = Math.Max(0, (widgetSize.Height - totalTextHeight) / 2);

            Rectangle topRect = new Rectangle(padX, topOffset, Math.Max(1, widgetSize.Width - padX * 2), safeLineH);
            Rectangle bottomRect = new Rectangle(padX, topOffset + safeLineH, Math.Max(1, widgetSize.Width - padX * 2), safeLineH);

            SolidBrush textBrush = GetCachedBrush(ref _cachedTextBrush, ref _cachedTextColor, textColor);
            SolidBrush upArrowBrush = GetCachedBrush(ref _cachedUpBrush, ref _cachedUpColor, upArrowColor);
            SolidBrush downArrowBrush = GetCachedBrush(ref _cachedDownBrush, ref _cachedDownColor, downArrowColor);

            g.DrawString(ArrowUp, font, upArrowBrush, topRect, LeftFormat);
            g.DrawString(upText, font, textBrush, topRect, RightFormat);

            g.DrawString(ArrowDown, font, downArrowBrush, bottomRect, LeftFormat);
            g.DrawString(downText, font, textBrush, bottomRect, RightFormat);
        }

        private static SolidBrush GetCachedBrush(ref SolidBrush brush, ref Color cachedColor, Color targetColor)
        {
            if (brush == null || cachedColor.ToArgb() != targetColor.ToArgb())
            {
                if (brush != null)
                {
                    brush.Dispose();
                }
                brush = new SolidBrush(targetColor);
                cachedColor = targetColor;
            }
            return brush;
        }
    }
}
