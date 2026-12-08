using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ConCon.Rendering;

namespace ConCon.UI.Controls
{
    internal enum MenuItemKind
    {
        Normal = 0,
        AdapterUp = 1,
        AdapterDown = 2,
        Exit = 3,
        Credit = 4
    }

    internal sealed class ChibiPixelMenuRenderer : ToolStripRenderer
    {
        private readonly ChibiPalette _palette;
        private readonly float _dpiScale;
        private readonly int _px;

        public ChibiPixelMenuRenderer(bool isLightTheme, float dpiScale)
        {
            _palette = ChibiPalette.ForTheme(isLightTheme);
            _dpiScale = dpiScale > 0 ? dpiScale : 1.0f;
            _px = Math.Max(2, (int)Math.Round(2.0f * _dpiScale));
        }

        public int PixelUnit
        {
            get { return _px; }
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (SolidBrush bg = new SolidBrush(_palette.Background))
            {
                e.Graphics.FillRectangle(bg, e.AffectedBounds);
            }
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode prevSmooth = g.SmoothingMode;
            PixelOffsetMode prevOffset = g.PixelOffsetMode;
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.None;

            try
            {
                int w = e.AffectedBounds.Width;
                int h = e.AffectedBounds.Height;
                int step = _px;

                if (w <= step * 4 || h <= step * 4)
                {
                    return;
                }

                using (SolidBrush outer = new SolidBrush(_palette.OuterBorder))
                using (SolidBrush inner = new SolidBrush(_palette.InnerBorder))
                {
                    // Outer stepped border matching CreateSteppedRegion(..., step)
                    g.FillRectangle(outer, step, 0, w - step * 2, step);
                    g.FillRectangle(outer, step, h - step, w - step * 2, step);
                    g.FillRectangle(outer, 0, step, step, h - step * 2);
                    g.FillRectangle(outer, w - step, step, step, h - step * 2);

                    g.FillRectangle(outer, step, step, step, step);
                    g.FillRectangle(outer, w - step * 2, step, step, step);
                    g.FillRectangle(outer, step, h - step * 2, step, step);
                    g.FillRectangle(outer, w - step * 2, h - step * 2, step, step);

                    // Inner pastel pixel frame
                    int t = Math.Max(1, _px / 2);
                    g.FillRectangle(inner, step * 2, step, w - step * 4, t);
                    g.FillRectangle(inner, step * 2, h - step - t, w - step * 4, t);
                    g.FillRectangle(inner, step, step * 2, t, h - step * 4);
                    g.FillRectangle(inner, w - step - t, step * 2, t, h - step * 4);
                }
            }
            finally
            {
                g.SmoothingMode = prevSmooth;
                g.PixelOffsetMode = prevOffset;
            }
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode prevSmooth = g.SmoothingMode;
            PixelOffsetMode prevOffset = g.PixelOffsetMode;
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.None;

            try
            {
                if (e.Item.Selected && e.Item.Enabled)
                {
                    int w = e.Item.Width;
                    int h = e.Item.Height;
                    int pad = 2;
                    int rw = w - pad * 2;
                    int rh = h - 2;
                    int t = Math.Max(1, _px / 2);

                    if (rw > t * 4 && rh > t * 4)
                    {
                        using (SolidBrush fill = new SolidBrush(_palette.HoverFill))
                        using (SolidBrush border = new SolidBrush(_palette.HoverBorder))
                        {
                            g.FillRectangle(fill, pad + t, 1 + t, rw - t * 2, rh - t * 2);

                            g.FillRectangle(border, pad + t, 1, rw - t * 2, t);
                            g.FillRectangle(border, pad + t, 1 + rh - t, rw - t * 2, t);
                            g.FillRectangle(border, pad, 1 + t, t, rh - t * 2);
                            g.FillRectangle(border, pad + rw - t, 1 + t, t, rh - t * 2);
                        }
                    }
                }

                ToolStripMenuItem menuItem = e.Item as ToolStripMenuItem;
                if (menuItem != null && !menuItem.Checked && menuItem.Tag is MenuItemKind)
                {
                    MenuItemKind kind = (MenuItemKind)menuItem.Tag;
                    if (kind != MenuItemKind.Normal && kind != MenuItemKind.Credit)
                    {
                        int iconSize = 5 * _px;
                        int marginW = (int)Math.Round(24 * _dpiScale);
                        int ix = Math.Max(4, (marginW - iconSize) / 2 + 2);
                        int iy = Math.Max(2, (e.Item.Height - iconSize) / 2);

                        if (kind == MenuItemKind.AdapterUp)
                        {
                            ChibiPixelArt.DrawStatusGem(g, ix, iy, _px, _palette.DownGreen, false);
                        }
                        else if (kind == MenuItemKind.AdapterDown)
                        {
                            ChibiPixelArt.DrawStatusGem(g, ix, iy, _px, _palette.MutedText, true);
                        }
                        else if (kind == MenuItemKind.Exit)
                        {
                            ChibiPixelArt.DrawExitCross(g, ix, iy, _px, _palette.UpRed);
                        }
                    }
                }
            }
            finally
            {
                g.SmoothingMode = prevSmooth;
                g.PixelOffsetMode = prevOffset;
            }
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            // rave was here. tiny pixel heart.
            int heartW = 7 * _px;
            int heartH = 6 * _px;
            int x = e.ImageRectangle.Left + (e.ImageRectangle.Width - heartW) / 2;
            int y = e.ImageRectangle.Top + (e.ImageRectangle.Height - heartH) / 2;

            ChibiPixelArt.DrawHeart(e.Graphics, x, y, _px, _palette.AccentPink, _palette.MascotHighlight);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode prevSmooth = g.SmoothingMode;
            PixelOffsetMode prevOffset = g.PixelOffsetMode;
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.None;

            try
            {
                int y = Math.Max(0, (e.Item.Height - _px) / 2);
                int left = (int)Math.Round(8 * _dpiScale);
                int right = e.Item.Width - left;

                using (SolidBrush dot = new SolidBrush(_palette.DotSeparator))
                {
                    for (int x = left; x < right; x += _px * 2)
                    {
                        g.FillRectangle(dot, x, y, _px, _px);
                    }
                }
            }
            finally
            {
                g.SmoothingMode = prevSmooth;
                g.PixelOffsetMode = prevOffset;
            }
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode prevSmooth = g.SmoothingMode;
            PixelOffsetMode prevOffset = g.PixelOffsetMode;
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.None;

            try
            {
                Color arrowColor = (e.Item != null && e.Item.Selected && e.Item.Enabled)
                    ? _palette.AccentPink
                    : _palette.MutedText;
                int apx = Math.Max(1, _px);
                int w = 3 * apx;
                int h = 5 * apx;
                int x = e.ArrowRectangle.Left + (e.ArrowRectangle.Width - w) / 2;
                int y = e.ArrowRectangle.Top + (e.ArrowRectangle.Height - h) / 2;

                using (SolidBrush b = new SolidBrush(arrowColor))
                {
                    g.FillRectangle(b, x, y, apx, 5 * apx);
                    g.FillRectangle(b, x + apx, y + apx, apx, 3 * apx);
                    g.FillRectangle(b, x + apx * 2, y + apx * 2, apx, apx);
                }
            }
            finally
            {
                g.SmoothingMode = prevSmooth;
                g.PixelOffsetMode = prevOffset;
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            ToolStripMenuItem menuItem = e.Item as ToolStripMenuItem;
            bool isChecked = (menuItem != null && menuItem.Checked);
            bool isCredit = (menuItem != null && menuItem.Tag is MenuItemKind && (MenuItemKind)menuItem.Tag == MenuItemKind.Credit);

            if (!e.Item.Enabled)
            {
                e.TextColor = _palette.MutedText;
            }
            else if (isCredit)
            {
                e.TextColor = e.Item.Selected ? _palette.Text : BlendColor(_palette.Text, _palette.Background, 0.75f);
            }
            else
            {
                e.TextColor = _palette.Text;
            }

            if (isChecked && e.TextFont != null && !e.TextFont.Bold)
            {
                using (Font boldFont = new Font(e.TextFont, FontStyle.Bold))
                {
                    e.TextFont = boldFont;
                    base.OnRenderItemText(e);
                }
            }
            else
            {
                base.OnRenderItemText(e);
            }
        }

        private static Color BlendColor(Color fg, Color bg, float alpha)
        {
            int r = (int)Math.Round(fg.R * alpha + bg.R * (1.0f - alpha));
            int g = (int)Math.Round(fg.G * alpha + bg.G * (1.0f - alpha));
            int b = (int)Math.Round(fg.B * alpha + bg.B * (1.0f - alpha));
            return Color.FromArgb(255, r, g, b);
        }
    }
}
