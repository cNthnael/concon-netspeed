using System;

namespace ConCon.Platform
{
    internal sealed class TaskbarGeometry
    {
        public NativeMethods.RECT ShellRect;
        public NativeMethods.RECT TrayRect;
        public NativeMethods.RECT RebarRect;
        public bool HasRebar;
        public float DpiScale;
        public bool IsHorizontal;
        public int BarThickness;
    }

    internal sealed class TaskbarDocker
    {
        private IntPtr _dockedShellWnd;
        private int _lastX = int.MinValue;
        private int _lastY = int.MinValue;
        private int _lastW = -1;
        private int _lastH = -1;

        public IntPtr DockedShellHandle
        {
            get { return _dockedShellWnd; }
        }

        public void Reset()
        {
            _dockedShellWnd = IntPtr.Zero;
            _lastX = int.MinValue;
            _lastY = int.MinValue;
            _lastW = -1;
            _lastH = -1;
        }

        public bool TryGetGeometry(out IntPtr shellTrayWnd, out TaskbarGeometry geom)
        {
            geom = null;
            shellTrayWnd = NativeMethods.FindWindow("Shell_TrayWnd", null);
            IntPtr trayNotifyWnd = shellTrayWnd != IntPtr.Zero
                ? NativeMethods.FindWindowEx(shellTrayWnd, IntPtr.Zero, "TrayNotifyWnd", null)
                : IntPtr.Zero;

            if (shellTrayWnd == IntPtr.Zero ||
                trayNotifyWnd == IntPtr.Zero ||
                !NativeMethods.IsWindow(shellTrayWnd) ||
                !NativeMethods.IsWindow(trayNotifyWnd))
            {
                _dockedShellWnd = IntPtr.Zero;
                return false;
            }

            if (!NativeMethods.IsWindowVisible(shellTrayWnd))
            {
                return false;
            }

            NativeMethods.RECT shellRect;
            NativeMethods.RECT trayRect;
            if (!NativeMethods.GetWindowRect(shellTrayWnd, out shellRect) ||
                !NativeMethods.GetWindowRect(trayNotifyWnd, out trayRect))
            {
                return false;
            }

            if (shellRect.Width <= 0 || shellRect.Height <= 0 || trayRect.Width <= 0 || trayRect.Height <= 0)
            {
                return false;
            }

            TaskbarGeometry g = new TaskbarGeometry();
            g.ShellRect = shellRect;
            g.TrayRect = trayRect;

            IntPtr rebarWnd = NativeMethods.FindWindowEx(shellTrayWnd, IntPtr.Zero, "ReBarWindow32", null);
            if (rebarWnd != IntPtr.Zero && NativeMethods.IsWindowVisible(rebarWnd))
            {
                NativeMethods.RECT rebarRect;
                if (NativeMethods.GetWindowRect(rebarWnd, out rebarRect))
                {
                    g.RebarRect = rebarRect;
                    g.HasRebar = true;
                }
            }

            uint dpi = NativeMethods.SafeGetDpiForWindow(shellTrayWnd);
            g.DpiScale = dpi > 0 ? dpi / 96.0f : 1.0f;
            g.IsHorizontal = shellRect.Width >= shellRect.Height;
            g.BarThickness = g.IsHorizontal ? shellRect.Height : shellRect.Width;

            geom = g;
            return true;
        }

        public bool DockAndPosition(
            IntPtr widgetHandle,
            IntPtr shellTrayWnd,
            TaskbarGeometry geom,
            int widgetWidth,
            int widgetHeight,
            bool currentlyVisible,
            out bool redockedOrShown)
        {
            redockedOrShown = false;
            bool justDocked = false;

            IntPtr actualParent = NativeMethods.GetParent(widgetHandle);
            int currentStyle = NativeMethods.GetWindowLongPtr(widgetHandle, NativeMethods.GWL_STYLE).ToInt32();
            bool hasChildStyle = (currentStyle & NativeMethods.WS_CHILD) != 0 && (currentStyle & NativeMethods.WS_POPUP) == 0;
            bool isCurrentlyDocked = (_dockedShellWnd == shellTrayWnd) && (actualParent == shellTrayWnd) && hasChildStyle;

            if (!isCurrentlyDocked)
            {
                int style = currentStyle;
                style &= ~NativeMethods.WS_POPUP;
                style |= NativeMethods.WS_CHILD | NativeMethods.WS_CLIPSIBLINGS;
                NativeMethods.SetWindowLongPtr(widgetHandle, NativeMethods.GWL_STYLE, new IntPtr(style));

                NativeMethods.SetParent(widgetHandle, shellTrayWnd);

                IntPtr verifiedParent = NativeMethods.GetParent(widgetHandle);
                int verifiedStyle = NativeMethods.GetWindowLongPtr(widgetHandle, NativeMethods.GWL_STYLE).ToInt32();
                if (verifiedParent != shellTrayWnd || (verifiedStyle & NativeMethods.WS_CHILD) == 0)
                {
                    _dockedShellWnd = IntPtr.Zero;
                    NativeMethods.ShowWindow(widgetHandle, NativeMethods.SW_HIDE);
                    return false;
                }

                _dockedShellWnd = shellTrayWnd;
                justDocked = true;
                // rave was here. quietly docked left of the tray.
            }

            if (!geom.IsHorizontal && widgetWidth > geom.ShellRect.Width - 4)
            {
                widgetWidth = Math.Max(48, geom.ShellRect.Width - 4);
            }

            int gap = (int)Math.Round(4 * geom.DpiScale);
            int x;
            int y;

            if (geom.IsHorizontal)
            {
                int rightEdge = geom.TrayRect.Left - geom.ShellRect.Left;

                if (geom.HasRebar &&
                    geom.RebarRect.Right > geom.RebarRect.Left &&
                    geom.RebarRect.Right < geom.TrayRect.Left &&
                    (geom.TrayRect.Left - geom.RebarRect.Right) < (int)(300 * geom.DpiScale))
                {
                    rightEdge = geom.RebarRect.Right - geom.ShellRect.Left;
                }

                x = Math.Max(0, rightEdge - widgetWidth - gap);
                y = Math.Max(0, (geom.ShellRect.Height - widgetHeight) / 2);
            }
            else
            {
                x = Math.Max(0, (geom.ShellRect.Width - widgetWidth) / 2);
                y = Math.Max(0, (geom.TrayRect.Top - geom.ShellRect.Top) - widgetHeight - gap);
            }

            bool isWinVisible = NativeMethods.IsWindowVisible(widgetHandle);
            bool geometryChanged = justDocked || x != _lastX || y != _lastY || widgetWidth != _lastW || widgetHeight != _lastH;
            if (geometryChanged || !currentlyVisible || !isWinVisible)
            {
                _lastX = x;
                _lastY = y;
                _lastW = widgetWidth;
                _lastH = widgetHeight;

                uint flags = NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW;
                if (justDocked)
                {
                    flags |= NativeMethods.SWP_FRAMECHANGED;
                }

                NativeMethods.SetWindowPos(widgetHandle, NativeMethods.HWND_TOP, x, y, widgetWidth, widgetHeight, flags);

                if (NativeMethods.GetParent(widgetHandle) != shellTrayWnd)
                {
                    _dockedShellWnd = IntPtr.Zero;
                    NativeMethods.ShowWindow(widgetHandle, NativeMethods.SW_HIDE);
                    return false;
                }

                if (justDocked || !currentlyVisible || !isWinVisible)
                {
                    redockedOrShown = true;
                }
            }

            return true;
        }
    }
}
