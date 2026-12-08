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
            int extraShadowPx,
            out int width,
            out int height,
            out int lineHeight)
        {
            using (Bitmap tmp = new Bitmap(1, 1, PixelFormat.Format32bppPArgb))
            using (Graphics g = Graphics.FromImage(tmp))
            using (StringFormat fmt = new StringFormat(StringFormatFlags.NoWrap))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                SizeF sSample = g.MeasureString(sampleText, font, 1000, fmt);
                SizeF sUp = g.MeasureString(upText, font, 1000, fmt);
                SizeF sDown = g.MeasureString(downText, font, 1000, fmt);
                SizeF sArrow = g.MeasureString(ArrowUp, font, 100, fmt);

                float valWidth = Math.Max(sSample.Width, Math.Max(sUp.Width, sDown.Width));
                int padX = (int)Math.Ceiling(4 * dpiScale);
                int colGap = (int)Math.Ceiling(2 * dpiScale);

                width = (int)Math.Ceiling(sArrow.Width + colGap + valWidth + padX * 2) + extraShadowPx;
                lineHeight = Math.Max(1, (int)Math.Ceiling(font.GetHeight(g)));
                height = Math.Min(barThickness, Math.Max(lineHeight * 2, (int)Math.Ceiling(lineHeight * 2 + 2 * dpiScale + extraShadowPx)));
            }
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
            Color downArrowColor,
            Color shadowColor,
            int shadowOffset)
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

            using (StringFormat leftFmt = new StringFormat(StringFormatFlags.NoWrap))
            using (StringFormat rightFmt = new StringFormat(StringFormatFlags.NoWrap))
            {
                leftFmt.Alignment = StringAlignment.Near;
                leftFmt.LineAlignment = StringAlignment.Center;
                leftFmt.Trimming = StringTrimming.None;

                rightFmt.Alignment = StringAlignment.Far;
                rightFmt.LineAlignment = StringAlignment.Center;
                rightFmt.Trimming = StringTrimming.None;

                if (shadowOffset > 0 && shadowColor.A > 0)
                {
                    Rectangle topShadow = new Rectangle(topRect.X + shadowOffset, topRect.Y + shadowOffset, topRect.Width, topRect.Height);
                    Rectangle bottomShadow = new Rectangle(bottomRect.X + shadowOffset, bottomRect.Y + shadowOffset, bottomRect.Width, bottomRect.Height);
                    using (SolidBrush shadowBrush = new SolidBrush(shadowColor))
                    {
                        g.DrawString(ArrowUp, font, shadowBrush, topShadow, leftFmt);
                        g.DrawString(upText, font, shadowBrush, topShadow, rightFmt);
                        g.DrawString(ArrowDown, font, shadowBrush, bottomShadow, leftFmt);
                        g.DrawString(downText, font, shadowBrush, bottomShadow, rightFmt);
                    }
                }

                using (SolidBrush textBrush = new SolidBrush(textColor))
                using (SolidBrush upArrowBrush = new SolidBrush(upArrowColor))
                using (SolidBrush downArrowBrush = new SolidBrush(downArrowColor))
                {
                    g.DrawString(ArrowUp, font, upArrowBrush, topRect, leftFmt);
                    g.DrawString(upText, font, textBrush, topRect, rightFmt);

                    g.DrawString(ArrowDown, font, downArrowBrush, bottomRect, leftFmt);
                    g.DrawString(downText, font, textBrush, bottomRect, rightFmt);
                }
            }
        }
    }
}
