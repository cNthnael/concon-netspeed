using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ConCon.Core;
using ConCon.Rendering;
using ConCon.UI.Controls;

namespace ConCon.UI.Themes
{
    internal sealed class ClassicTheme : IWidgetTheme
    {
        private Font _cachedFont;
        private float _cachedFontSizePx;

        public ThemeMode Mode
        {
            get { return ThemeMode.Classic; }
        }

        private Font GetOrCreateFont(float fontSizePx)
        {
            if (_cachedFont == null || Math.Abs(_cachedFontSizePx - fontSizePx) > 0.01f)
            {
                if (_cachedFont != null)
                {
                    _cachedFont.Dispose();
                }
                _cachedFont = EmbeddedFonts.CreateClassicFont(fontSizePx, FontStyle.Regular);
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
            float fontSizePx = Math.Min(barThickness * 0.36f, (9.0f + 5.0f * t) * dpiScale);
            string sampleText = ReadoutTextRenderer.GetSampleTextForUnit(config.Unit);

            ReadoutMetrics m = new ReadoutMetrics();
            m.FontSizePx = fontSizePx;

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
                ? Color.FromArgb(0xE8, 0x00, 0x00, 0x00)
                : Color.FromArgb(0xF2, 0xFF, 0xFF, 0xFF);
            Color upArrowColor = isLightTaskbar
                ? Color.FromArgb(0xFF, 0xD9, 0x2B, 0x3A)
                : Color.FromArgb(0xFF, 0xFF, 0x5C, 0x6C);
            Color downArrowColor = isLightTaskbar
                ? Color.FromArgb(0xFF, 0x16, 0xA3, 0x4A)
                : Color.FromArgb(0xFF, 0x4A, 0xDE, 0x80);

            int lineHeight = Math.Max(1, metrics != null ? metrics.LineHeight : 13);
            float fontSizePx = (metrics != null && metrics.FontSizePx > 0) ? metrics.FontSizePx : 9.0f;
            // rave was here. classic never dies.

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
            SliderStyle style = new SliderStyle();
            style.Background = SystemColors.Menu;
            style.Text = SystemColors.MenuText;
            style.Accent = SystemColors.Highlight;
            style.Trough = SystemColors.Window;
            style.Border = SystemColors.ControlDark;
            style.Ticks = SystemColors.ControlDark;
            style.ThumbFill = SystemColors.ControlLightLight;
            style.ThumbBorder = SystemColors.ControlDarkDark;
            style.ThumbBorderActive = SystemColors.Highlight;
            style.FontFamily = "Segoe UI";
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
            headerHost = null;
            menu.ShowImageMargin = true;
            menu.ShowCheckMargin = false;
        }

        public void ApplySubMenuStyle(
            ToolStripDropDown dropDown,
            bool isLightTaskbar,
            float dpiScale,
            List<IDisposable> ownedResources)
        {
            ToolStripDropDownMenu dropMenu = dropDown as ToolStripDropDownMenu;
            if (dropMenu != null)
            {
                dropMenu.ShowImageMargin = true;
                dropMenu.ShowCheckMargin = false;
            }
        }

        public void ApplyMenuItemStyle(ToolStripMenuItem item, MenuItemKind kind)
        {
            if (kind == MenuItemKind.Credit)
            {
                item.ForeColor = ChibiPixelArt.BlendColor(SystemColors.MenuText, SystemColors.Menu, 0.75f);
            }
        }
    }
}
