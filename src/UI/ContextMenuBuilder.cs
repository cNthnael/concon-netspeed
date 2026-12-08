using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using ConCon.Core;
using ConCon.Platform;
using ConCon.UI.Controls;
using ConCon.UI.Themes;

namespace ConCon.UI
{
    internal sealed class MenuSession : IDisposable
    {
        private readonly ContextMenuStrip _menu;
        private readonly List<IDisposable> _ownedResources;
        private bool _disposed;

        public MenuSession(ContextMenuStrip menu, List<IDisposable> ownedResources)
        {
            _menu = menu;
            _ownedResources = ownedResources;
        }

        public ContextMenuStrip Menu
        {
            get { return _menu; }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;

            if (_ownedResources != null)
            {
                for (int i = 0; i < _ownedResources.Count; i++)
                {
                    IDisposable res = _ownedResources[i];
                    if (res != null)
                    {
                        res.Dispose();
                    }
                }
                _ownedResources.Clear();
            }

            if (_menu != null)
            {
                _menu.Dispose();
            }
        }
    }

    internal static class ContextMenuBuilder
    {
        private const string AuthorUrl = "https://github.com/cNthnael";

        public static MenuSession Build(
            AppConfig config,
            bool isLightTaskbar,
            float dpiScale,
            string activeAdapterName,
            Action onConfigChanged,
            Action<int> onScalePreview,
            Action onExitRequested)
        {
            return Build(
                config,
                isLightTaskbar,
                dpiScale,
                activeAdapterName,
                onConfigChanged,
                onScalePreview,
                onExitRequested,
                false,
                null);
        }

        public static MenuSession Build(
            AppConfig config,
            bool isLightTaskbar,
            float dpiScale,
            string activeAdapterName,
            Action onConfigChanged,
            Action<int> onScalePreview,
            Action onExitRequested,
            bool liveMascot)
        {
            return Build(
                config,
                isLightTaskbar,
                dpiScale,
                activeAdapterName,
                onConfigChanged,
                onScalePreview,
                onExitRequested,
                liveMascot,
                null);
        }

        public static MenuSession Build(
            AppConfig config,
            bool isLightTaskbar,
            float dpiScale,
            string activeAdapterName,
            Action onConfigChanged,
            Action<int> onScalePreview,
            Action onExitRequested,
            bool liveMascot,
            Action onLogoTripleClick)
        {
            IWidgetTheme theme = ThemeFactory.GetTheme(config.Theme);
            List<IDisposable> ownedResources = new List<IDisposable>();
            ContextMenuStrip menu = new ContextMenuStrip();

            ToolStripControlHost headerHost;
            theme.ApplyMenuStyle(menu, isLightTaskbar, dpiScale, activeAdapterName, ownedResources, out headerHost);
            if (headerHost != null)
            {
                ChibiMenuHeaderControl chibiHeader = headerHost.Control as ChibiMenuHeaderControl;
                if (chibiHeader != null)
                {
                    chibiHeader.ConfigureHiddenToggle(config.QuietMode, onLogoTripleClick);
                    if (liveMascot && !config.QuietMode)
                    {
                        chibiHeader.EnableLiveMode();
                    }
                }
            }

            ToolStripMenuItem autoItem = CreateItem("Auto (Active)", MenuItemKind.Normal, theme);
            autoItem.Checked = string.Equals(config.AdapterId, AppConfig.AutoAdapterId, StringComparison.OrdinalIgnoreCase);
            autoItem.Click += delegate
            {
                config.AdapterId = AppConfig.AutoAdapterId;
                config.Save();
                if (onConfigChanged != null)
                {
                    onConfigChanged();
                }
            };
            menu.Items.Add(autoItem);
            menu.Items.Add(new ToolStripSeparator());

            List<AdapterInfo> adapters = NetworkMonitor.GetVisibleAdapters();
            if (adapters.Count == 0)
            {
                ToolStripMenuItem emptyItem = CreateItem("No adapters found", MenuItemKind.Normal, theme);
                emptyItem.Enabled = false;
                menu.Items.Add(emptyItem);
            }
            else
            {
                for (int i = 0; i < adapters.Count; i++)
                {
                    AdapterInfo adapter = adapters[i];
                    string label = adapter.IsUp ? adapter.Name : adapter.Name + " (Disconnected)";
                    ToolStripMenuItem item = CreateItem(
                        label,
                        adapter.IsUp ? MenuItemKind.AdapterUp : MenuItemKind.AdapterDown,
                        theme);
                    item.ToolTipText = adapter.Description;
                    item.Checked = string.Equals(config.AdapterId, adapter.Id, StringComparison.OrdinalIgnoreCase);

                    string capturedId = adapter.Id;
                    item.Click += delegate
                    {
                        config.AdapterId = capturedId;
                        config.Save();
                        if (onConfigChanged != null)
                        {
                            onConfigChanged();
                        }
                    };
                    menu.Items.Add(item);
                }
            }

            menu.Items.Add(new ToolStripSeparator());

            AddUnitItem(menu, config, theme, "KB/s", SpeedUnit.KBps, onConfigChanged);
            AddUnitItem(menu, config, theme, "MB/s", SpeedUnit.MBps, onConfigChanged);
            AddUnitItem(menu, config, theme, "Kbps", SpeedUnit.Kbps, onConfigChanged);
            AddUnitItem(menu, config, theme, "Mbps", SpeedUnit.Mbps, onConfigChanged);

            menu.Items.Add(new ToolStripSeparator());

            SizeSliderControl sliderControl = new SizeSliderControl(
                theme.GetSliderStyle(isLightTaskbar),
                dpiScale,
                config.ScalePercent,
                188,
                delegate(int pct)
                {
                    config.ScalePercent = pct;
                    if (onScalePreview != null)
                    {
                        onScalePreview(pct);
                    }
                },
                delegate(int pct)
                {
                    config.ScalePercent = pct;
                    config.Save();
                });
            ToolStripControlHost sliderHost = new ToolStripControlHost(sliderControl);
            sliderHost.AutoSize = false;
            sliderHost.Size = sliderControl.Size;
            sliderHost.Margin = new Padding(2, 2, 2, 2);
            sliderHost.Padding = Padding.Empty;
            menu.Items.Add(sliderHost);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem themeMenu = CreateItem("Theme", MenuItemKind.Normal, theme);
            AddThemeItem(themeMenu, config, theme, "Classic", ThemeMode.Classic, onConfigChanged);
            AddThemeItem(themeMenu, config, theme, "Pixel", ThemeMode.Pixel, onConfigChanged);
            theme.ApplySubMenuStyle(themeMenu.DropDown, isLightTaskbar, dpiScale, ownedResources);
            menu.Items.Add(themeMenu);

            ToolStripMenuItem refreshMenu = CreateItem("Refresh", MenuItemKind.Normal, theme);
            AddRefreshItem(refreshMenu, config, theme, "0.5s (Fast)", 500, onConfigChanged);
            AddRefreshItem(refreshMenu, config, theme, "1s (Default)", 1000, onConfigChanged);
            AddRefreshItem(refreshMenu, config, theme, "2s (Saver)", 2000, onConfigChanged);
            theme.ApplySubMenuStyle(refreshMenu.DropDown, isLightTaskbar, dpiScale, ownedResources);
            menu.Items.Add(refreshMenu);

            bool startupEnabled = StartupManager.IsEnabled();
            ToolStripMenuItem startupItem = CreateItem("Start with Windows", MenuItemKind.Normal, theme);
            startupItem.Checked = startupEnabled;
            startupItem.Click += delegate
            {
                StartupManager.SetEnabled(!startupEnabled);
            };
            menu.Items.Add(startupItem);

            ToolStripMenuItem exitItem = CreateItem("Exit", MenuItemKind.Exit, theme);
            exitItem.Click += delegate
            {
                if (onExitRequested != null)
                {
                    onExitRequested();
                }
            };
            menu.Items.Add(exitItem);

            ToolStripMenuItem creditItem = CreateItem("Who?", MenuItemKind.Credit, theme);
            creditItem.ToolTipText = AuthorUrl;
            creditItem.Click += delegate
            {
                OpenAuthorPage();
            };
            menu.Items.Add(creditItem);

            Size initialPref = menu.GetPreferredSize(Size.Empty);
            int targetContentWidth = initialPref.Width - menu.Padding.Horizontal - 4;
            if (headerHost != null && headerHost.Control != null && targetContentWidth > headerHost.Control.Width)
            {
                headerHost.Control.Width = targetContentWidth;
                headerHost.Size = headerHost.Control.Size;
            }
            if (targetContentWidth > sliderControl.Width)
            {
                sliderControl.Width = targetContentWidth;
                sliderHost.Size = sliderControl.Size;
            }

            return new MenuSession(menu, ownedResources);
        }

        public static void ShowAtWidget(MenuSession session, Control widget, IntPtr watcherHandle)
        {
            if (session == null || session.Menu == null || widget == null)
            {
                return;
            }

            Point screenOrigin = widget.PointToScreen(new Point(0, 0));
            Size preferred = session.Menu.GetPreferredSize(Size.Empty);
            Screen screen = Screen.FromPoint(screenOrigin);
            Rectangle workArea = screen.WorkingArea;

            int showX = screenOrigin.X;
            int showY = screenOrigin.Y - preferred.Height;

            if (showY < workArea.Top)
            {
                showY = screenOrigin.Y + widget.Height;
            }

            if (showX + preferred.Width > screen.Bounds.Right)
            {
                showX = screen.Bounds.Right - preferred.Width;
            }
            if (showX < screen.Bounds.Left)
            {
                showX = screen.Bounds.Left;
            }

            NativeMethods.SetForegroundWindow(watcherHandle);
            // rave was here.
            session.Menu.Show(new Point(showX, showY));
            NativeMethods.PostMessage(watcherHandle, NativeMethods.WM_NULL, IntPtr.Zero, IntPtr.Zero);
        }

        private static ToolStripMenuItem CreateItem(string text, MenuItemKind kind, IWidgetTheme theme)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            theme.ApplyMenuItemStyle(item, kind);
            return item;
        }

        private static void AddUnitItem(
            ContextMenuStrip menu,
            AppConfig config,
            IWidgetTheme theme,
            string label,
            SpeedUnit unit,
            Action onConfigChanged)
        {
            ToolStripMenuItem item = CreateItem(label, MenuItemKind.Normal, theme);
            item.Checked = (config.Unit == unit);
            item.Click += delegate
            {
                config.Unit = unit;
                config.Save();
                if (onConfigChanged != null)
                {
                    onConfigChanged();
                }
            };
            menu.Items.Add(item);
        }

        private static void AddThemeItem(
            ToolStripMenuItem parentMenu,
            AppConfig config,
            IWidgetTheme activeTheme,
            string label,
            ThemeMode mode,
            Action onConfigChanged)
        {
            ToolStripMenuItem item = CreateItem(label, MenuItemKind.Normal, activeTheme);
            item.Checked = (config.Theme == mode);
            item.Click += delegate
            {
                if (config.Theme != mode)
                {
                    config.Theme = mode;
                    config.Save();
                    if (onConfigChanged != null)
                    {
                        onConfigChanged();
                    }
                }
            };
            parentMenu.DropDownItems.Add(item);
        }

        private static void AddRefreshItem(
            ToolStripMenuItem parentMenu,
            AppConfig config,
            IWidgetTheme activeTheme,
            string label,
            int refreshMs,
            Action onConfigChanged)
        {
            ToolStripMenuItem item = CreateItem(label, MenuItemKind.Normal, activeTheme);
            item.Checked = (config.RefreshMs == refreshMs);
            item.Click += delegate
            {
                if (config.RefreshMs != refreshMs)
                {
                    config.RefreshMs = refreshMs;
                    config.Save();
                    if (onConfigChanged != null)
                    {
                        onConfigChanged();
                    }
                }
            };
            parentMenu.DropDownItems.Add(item);
        }

        private static void OpenAuthorPage()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(AuthorUrl);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch
            {
            }
        }
    }
}
