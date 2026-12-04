using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using ConCon.Rendering;

namespace ConCon.UI.Controls
{
    internal sealed class ChibiMenuHeaderControl : Control
    {
        private readonly ChibiPalette _palette;
        private readonly string _adapterName;
        private readonly int _px;
        private readonly float _dpiScale;

        public ChibiMenuHeaderControl(bool isLightTheme, float dpiScale, string adapterName, int minWidth)
        {
            _palette = ChibiPalette.ForTheme(isLightTheme);
            _dpiScale = dpiScale > 0 ? dpiScale : 1.0f;
            _px = Math.Max(2, (int)Math.Round(2.0f * _dpiScale));
            _adapterName = string.IsNullOrEmpty(adapterName) ? "Auto" : adapterName;

            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            TabStop = false;

            int h = Math.Max((int)Math.Round(34 * _dpiScale), ChibiPixelArt.MascotHeight(_px) + 10);
            int w = Math.Max(minWidth, (int)Math.Round(188 * _dpiScale));
            Size = new Size(w, h);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.None;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using (SolidBrush bgBrush = new SolidBrush(_palette.HeaderBg))
            using (SolidBrush titleBrush = new SolidBrush(_palette.Text))
            using (SolidBrush subBrush = new SolidBrush(_palette.MutedText))
            using (SolidBrush dotBrush = new SolidBrush(_palette.DotSeparator))
            using (Font titleFont = EmbeddedFonts.CreatePixelFont(15.0f * _dpiScale, FontStyle.Regular))
            using (Font subFont = new Font("Consolas", 7.5f, FontStyle.Regular))
            using (StringFormat fmt = new StringFormat(StringFormatFlags.NoWrap))
            {
                fmt.Trimming = StringTrimming.EllipsisCharacter;
                g.FillRectangle(bgBrush, ClientRectangle);

                int padX = (int)Math.Round(6 * _dpiScale);
                int mascotW = ChibiPixelArt.MascotWidth(_px);
                int mascotH = ChibiPixelArt.MascotHeight(_px);
                int mascotY = Math.Max(1, (Height - mascotH - _px) / 2);

                ChibiPixelArt.DrawMascot(g, padX, mascotY, _px, _palette);

                int arrowsW = 11 * _px;
                int arrowsX = Width - padX - arrowsW;
                int arrowsY = Math.Max(2, (Height - 5 * _px - _px) / 2);
                ChibiPixelArt.DrawTinyUpDownArrows(g, arrowsX, arrowsY, _px, _palette.UpRed, _palette.DownGreen);

                int textX = padX + mascotW + (int)Math.Round(8 * _dpiScale);
                int textW = Math.Max(20, arrowsX - textX - (int)Math.Round(6 * _dpiScale));

                int titleH = (int)Math.Ceiling(titleFont.GetHeight(g));
                int subH = (int)Math.Ceiling(subFont.GetHeight(g));
                int titleY = Math.Max(1, (Height - (titleH + subH - 2) - _px) / 2);
                Rectangle titleRect = new Rectangle(textX, titleY, textW, titleH);
                Rectangle subRect = new Rectangle(textX, titleRect.Bottom - 2, textW, subH);

                g.DrawString("ConCon", titleFont, titleBrush, titleRect, fmt);
                g.DrawString(_adapterName, subFont, subBrush, subRect, fmt);

                int dotY = Height - _px;
                for (int dx = 2; dx < Width - 2; dx += _px * 2)
                {
                    g.FillRectangle(dotBrush, dx, dotY, _px, _px);
                }
            }
        }
    }
}
