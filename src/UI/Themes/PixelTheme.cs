using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ConCon.Core;
using ConCon.Rendering;
using ConCon.UI.Controls;

namespace ConCon.UI.Themes
{
    internal sealed class PixelTheme : IWidgetTheme
    {
        private sealed class DropDownRegionCleanup : IDisposable
        {
            private ToolStripDropDown _dropDown;

            public DropDownRegionCleanup(ToolStripDropDown dropDown)
            {
                _dropDown = dropDown;
            }

            public void Dispose()
            {
                if (_dropDown != null)
                {
                    Region r = _dropDown.Region;
                    _dropDown.Region = null;
                    if (r != null)
                    {
                        r.Dispose();
                    }
                    _dropDown = null;
                }
            }
        }

        private Font _cachedFont;
        private float _cachedFontSizePx;

        public ThemeMode Mode
        {
            get { return ThemeMode.Pixel; }
        }

        private Font GetOrCreateFont(float fontSizePx)
        {
            if (_cachedFont == null || Math.Abs(_cachedFontSizePx - fontSizePx) > 0.01f)
            {
                if (_cachedFont != null)
                {
                    _cachedFont.Dispose();
                }
                _cachedFont = EmbeddedFonts.CreatePixelFont(fontSizePx, FontStyle.Regular);
                _cachedFontSizePx = fontSizePx;
            }
            return _cachedFont;
        }

        public ReadoutMetrics MeasureReadout(
            int barThickness,
            float dpiScale,
            AppConfig config,
            string upText,
            string downText)
        {
            float t = (config.ScalePercent - AppConfig.MinScalePercent) /
                      (float)(AppConfig.MaxScalePercent - AppConfig.MinScalePercent);
            float fontSizePx = Math.Min(barThickness * 0.335f, (9.5f + 4.0f * t) * dpiScale);
            string sampleText = ReadoutTextRenderer.GetSampleTextForUnit(config.Unit);

            ReadoutMetrics m = new ReadoutMetrics();
            m.FontSizePx = fontSizePx;
            // rave was here.

            Font font = GetOrCreateFont(fontSizePx);
            int w;
            int h;
            int lh;
            ReadoutTextRenderer.Measure(font, dpiScale, barThickness, sampleText, upText, downText, out w, out h, out lh);
            m.WidgetWidth = w;
            m.WidgetHeight = h;
            m.LineHeight = lh;

            return m;
        }

        public void DrawReadout(
            Graphics g,
            Size widgetSize,
            ReadoutMetrics metrics,
            bool isLightTaskbar,
            float dpiScale,
            AppConfig config,
            string upText,
            string downText)
        {
            Color textColor = isLightTaskbar
                ? Color.FromArgb(0xE8, 0x18, 0x18, 0x20)
                : Color.FromArgb(0xF6, 0xFF, 0xFC, 0xF8);
            Color upArrowColor = isLightTaskbar
                ? Color.FromArgb(0xFF, 0xD9, 0x2B, 0x3A)
                : Color.FromArgb(0xFF, 0xFF, 0x5C, 0x6C);
            Color downArrowColor = isLightTaskbar
                ? Color.FromArgb(0xFF, 0x16, 0xA3, 0x4A)
                : Color.FromArgb(0xFF, 0x4A, 0xDE, 0x80);

            int lineHeight = Math.Max(1, metrics != null ? metrics.LineHeight : 14);
            float fontSizePx = (metrics != null && metrics.FontSizePx > 0) ? metrics.FontSizePx : 10.0f;

            Font font = GetOrCreateFont(fontSizePx);
            ReadoutTextRenderer.Draw(
                g,
                font,
                widgetSize,
                dpiScale,
                lineHeight,
                upText,
                downText,
                textColor,
                upArrowColor,
                downArrowColor);
        }

        public SliderStyle GetSliderStyle(bool isLightTaskbar)
        {
            ChibiPalette palette = ChibiPalette.ForTheme(isLightTaskbar);
            SliderStyle style = new SliderStyle();
            style.Background = palette.Background;
            style.Text = palette.Text;
            style.Accent = palette.AccentPink;
            style.Trough = palette.HeaderBg;
            style.Border = palette.OuterBorder;
            style.Ticks = palette.DotSeparator;
            style.ThumbFill = palette.MascotFace;
            style.ThumbBorder = palette.OuterBorder;
            style.ThumbBorderActive = palette.HoverBorder;
            style.FontFamily = "Consolas";
            return style;
        }

        public void ApplyMenuStyle(
            ContextMenuStrip menu,
            bool isLightTaskbar,
            float dpiScale,
            string activeAdapterName,
            List<IDisposable> ownedResources,
            out ToolStripControlHost headerHost)
        {
            Font menuFont = new Font("Consolas", 9.0f, FontStyle.Regular);
            ownedResources.Add(menuFont);

            menu.Font = menuFont;
            ApplyDropDownSurface(menu, isLightTaskbar, dpiScale, menuFont, ownedResources);

            ChibiMenuHeaderControl headerControl = new ChibiMenuHeaderControl(isLightTaskbar, dpiScale, activeAdapterName, 188);
            headerHost = new ToolStripControlHost(headerControl);
            headerHost.AutoSize = false;
            headerHost.Size = headerControl.Size;
            headerHost.Margin = new Padding(2, 2, 2, 4);
            headerHost.Padding = Padding.Empty;
            menu.Items.Add(headerHost);
        }

        public void ApplySubMenuStyle(
            ToolStripDropDown dropDown,
            bool isLightTaskbar,
            float dpiScale,
            List<IDisposable> ownedResources)
        {
            Font subFont = new Font("Consolas", 9.0f, FontStyle.Regular);
            ownedResources.Add(subFont);
            ApplyDropDownSurface(dropDown, isLightTaskbar, dpiScale, subFont, ownedResources);
        }

        public void ApplyMenuItemStyle(ToolStripMenuItem item, MenuItemKind kind)
        {
            item.Tag = kind;
            item.Padding = new Padding(2, 3, 6, 3);
        }

        private static void ApplyDropDownSurface(
            ToolStripDropDown dropDown,
            bool isLightTaskbar,
            float dpiScale,
            Font font,
            List<IDisposable> ownedResources)
        {
            ChibiPixelMenuRenderer renderer = new ChibiPixelMenuRenderer(isLightTaskbar, dpiScale);
            ChibiPalette palette = ChibiPalette.ForTheme(isLightTaskbar);

            dropDown.Renderer = renderer;
            dropDown.DropShadowEnabled = false;
            dropDown.BackColor = palette.Background;
            dropDown.Font = font;
            dropDown.Padding = new Padding(6, 6, 6, 6);

            ToolStripDropDownMenu dropMenu = dropDown as ToolStripDropDownMenu;
            if (dropMenu != null)
            {
                dropMenu.ShowImageMargin = true;
                dropMenu.ShowCheckMargin = false;
            }

            int step = renderer.PixelUnit;
            dropDown.Layout += delegate
            {
                ApplySteppedMenuRegion(dropDown, step);
            };
            dropDown.Opened += delegate
            {
                ApplySteppedMenuRegion(dropDown, step);
            };

            ownedResources.Add(new DropDownRegionCleanup(dropDown));
        }

        private static void ApplySteppedMenuRegion(ToolStripDropDown menu, int step)
        {
            if (menu == null || menu.Width <= 0 || menu.Height <= 0)
            {
                return;
            }

            Region oldRegion = menu.Region;
            menu.Region = ChibiPixelArt.CreateSteppedRegion(menu.Width, menu.Height, step);
            if (oldRegion != null)
            {
                oldRegion.Dispose();
            }
        }
    }
}
