using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ConCon.Core;
using ConCon.UI.Controls;

namespace ConCon.UI.Themes
{
    internal sealed class ReadoutMetrics
    {
        public int WidgetWidth;
        public int WidgetHeight;
        public int ContentWidth;
        public int ContentHeight;
        public float FontSizePx;
        public int LineHeight;
    }

    internal interface IWidgetTheme
    {
        ThemeMode Mode { get; }

        ReadoutMetrics MeasureReadout(
            int barThickness,
            float dpiScale,
            AppConfig config,
            string upText,
            string downText);

        void DrawReadout(
            Graphics g,
            Size widgetSize,
            ReadoutMetrics metrics,
            bool isLightTaskbar,
            float dpiScale,
            AppConfig config,
            string upText,
            string downText);

        SliderStyle GetSliderStyle(bool isLightTaskbar);

        void ApplyMenuStyle(
            ContextMenuStrip menu,
            bool isLightTaskbar,
            float dpiScale,
            string activeAdapterName,
            List<IDisposable> ownedResources,
            out ToolStripControlHost headerHost);

        void ApplySubMenuStyle(
            ToolStripDropDown dropDown,
            bool isLightTaskbar,
            float dpiScale,
            List<IDisposable> ownedResources);

        void ApplyMenuItemStyle(ToolStripMenuItem item, MenuItemKind kind);
    }
}
