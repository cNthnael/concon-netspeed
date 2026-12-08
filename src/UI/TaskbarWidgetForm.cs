using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using ConCon.Core;
using ConCon.Platform;
using ConCon.UI.Themes;

namespace ConCon.UI
{
    internal sealed class TaskbarWidgetForm : Form
    {
        private readonly AppConfig _config;
        private readonly TaskbarWatcherForm _watcher;
        private readonly TaskbarDocker _docker;
        private readonly Action _onConfigChanged;
        private readonly Action _onExitRequested;
        private readonly ToolTip _toolTip;

        private bool _layeredFallback;
        private bool _isLightTheme;
        private float _lastDpiScale = 1.0f;
        private ReadoutMetrics _lastMetrics;

        private string _upText = "--";
        private string _downText = "--";
        private string _currentAdapterName = "Auto";
        private string _lastToolTipText = string.Empty;
        private MenuSession _activeMenuSession;
        private TrayMascotOverlay _mascotOverlay;
        private DateTime _aliveUntilUtc = DateTime.MinValue;

        public TaskbarWidgetForm(
            AppConfig config,
            TaskbarWatcherForm watcher,
            Action onConfigChanged,
            Action onExitRequested)
        {
            _config = config;
            _watcher = watcher;
            _docker = new TaskbarDocker();
            _onConfigChanged = onConfigChanged;
            _onExitRequested = onExitRequested;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(74, 20);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);

            _toolTip = new ToolTip();
            _toolTip.ShowAlways = true;
            _toolTip.InitialDelay = 400;
            _toolTip.ReshowDelay = 200;

            RefreshTheme();
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
                if (!_layeredFallback)
                {
                    cp.ExStyle |= NativeMethods.WS_EX_LAYERED;
                }
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_MOUSEACTIVATE)
            {
                m.Result = new IntPtr(NativeMethods.MA_NOACTIVATE);
                return;
            }
            base.WndProc(ref m);
        }

        public void RefreshTheme()
        {
            _isLightTheme = SystemTheme.IsLightTaskbar();
        }

        public void UpdateSample(SpeedSample sample)
        {
            if (sample == null || !sample.IsConnected)
            {
                _upText = "--";
                _downText = "--";
            }
            else
            {
                _upText = NetworkMonitor.FormatSpeed(sample.UploadBytesPerSec, _config.Unit);
                _downText = NetworkMonitor.FormatSpeed(sample.DownloadBytesPerSec, _config.Unit);
            }

            string name = (sample != null && !string.IsNullOrEmpty(sample.AdapterName))
                ? sample.AdapterName
                : "No active adapter";
            _currentAdapterName = name;

            string tip;
            if (sample != null && sample.IsConnected)
            {
                tip = string.Format("{0}\r\nUp: {1}  Down: {2}", name, _upText, _downText);
            }
            else
            {
                tip = string.Format("{0}\r\nDisconnected", name);
            }

            if (!string.Equals(_lastToolTipText, tip, StringComparison.Ordinal))
            {
                _lastToolTipText = tip;
                _toolTip.SetToolTip(this, tip);
            }

            EnsureDockedAndPositioned();
            Redraw();
        }

        public void ForceRedock()
        {
            _docker.Reset();
            RefreshTheme();
            EnsureDockedAndPositioned();
            Redraw();
        }

        public void EnsureDockedAndPositioned()
        {
            IntPtr shellTrayWnd;
            TaskbarGeometry geom;
            if (!_docker.TryGetGeometry(out shellTrayWnd, out geom))
            {
                if (Visible)
                {
                    Visible = false;
                }
                return;
            }

            if (!IsHandleCreated)
            {
                CreateHandle();
            }

            _lastDpiScale = geom.DpiScale;
            IWidgetTheme theme = ThemeFactory.GetTheme(_config.Theme);
            _lastMetrics = theme.MeasureReadout(geom.BarThickness, geom.DpiScale, _config, _upText, _downText);

            bool needShow;
            _docker.DockAndPosition(
                Handle,
                shellTrayWnd,
                geom,
                _lastMetrics.WidgetWidth,
                _lastMetrics.WidgetHeight,
                Visible,
                out needShow);

            if (needShow)
            {
                Visible = true;
            }
        }

        private void Redraw()
        {
            if (_docker.DockedShellHandle == IntPtr.Zero || !IsHandleCreated || Width <= 0 || Height <= 0)
            {
                return;
            }

            if (_layeredFallback)
            {
                Invalidate();
                return;
            }

            RenderLayered();
        }

        private void RenderLayered()
        {
            using (Bitmap bmp = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    // Alpha=1 keeps the background visually transparent while receiving mouse clicks/hover.
                    // rave was here.
                    g.Clear(Color.FromArgb(1, 0, 0, 0));
                    DrawSpeedLines(g);
                }

                IntPtr screenDc = IntPtr.Zero;
                IntPtr memDc = IntPtr.Zero;
                IntPtr hBitmap = IntPtr.Zero;
                IntPtr oldBitmap = IntPtr.Zero;

                try
                {
                    screenDc = NativeMethods.GetDC(IntPtr.Zero);
                    memDc = NativeMethods.CreateCompatibleDC(screenDc);
                    hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
                    oldBitmap = NativeMethods.SelectObject(memDc, hBitmap);

                    NativeMethods.SIZE size = new NativeMethods.SIZE(Width, Height);
                    NativeMethods.POINT srcPt = new NativeMethods.POINT(0, 0);
                    NativeMethods.BLENDFUNCTION blend = new NativeMethods.BLENDFUNCTION();
                    blend.BlendOp = NativeMethods.AC_SRC_OVER;
                    blend.BlendFlags = 0;
                    blend.SourceConstantAlpha = 255;
                    blend.AlphaFormat = NativeMethods.AC_SRC_ALPHA;

                    bool ok = NativeMethods.UpdateLayeredWindow(
                        Handle,
                        screenDc,
                        IntPtr.Zero,
                        ref size,
                        memDc,
                        ref srcPt,
                        0,
                        ref blend,
                        NativeMethods.ULW_ALPHA);

                    if (!ok)
                    {
                        SwitchToOpaqueFallback();
                    }
                }
                finally
                {
                    if (memDc != IntPtr.Zero && oldBitmap != IntPtr.Zero)
                    {
                        NativeMethods.SelectObject(memDc, oldBitmap);
                    }
                    if (hBitmap != IntPtr.Zero)
                    {
                        NativeMethods.DeleteObject(hBitmap);
                    }
                    if (memDc != IntPtr.Zero)
                    {
                        NativeMethods.DeleteDC(memDc);
                    }
                    if (screenDc != IntPtr.Zero)
                    {
                        NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
                    }
                }
            }
        }

        private void SwitchToOpaqueFallback()
        {
            if (_layeredFallback)
            {
                return;
            }

            _layeredFallback = true;
            int exStyle = NativeMethods.GetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE).ToInt32();
            exStyle &= ~NativeMethods.WS_EX_LAYERED;
            NativeMethods.SetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE, new IntPtr(exStyle));
            NativeMethods.SetWindowPos(
                Handle,
                IntPtr.Zero,
                0,
                0,
                0,
                0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_FRAMECHANGED);
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (!_layeredFallback)
            {
                return;
            }

            Color bg = _isLightTheme
                ? Color.FromArgb(0xEE, 0xEE, 0xEE)
                : Color.FromArgb(0x1F, 0x1F, 0x1F);
            using (SolidBrush b = new SolidBrush(bg))
            {
                e.Graphics.FillRectangle(b, ClientRectangle);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (_layeredFallback)
            {
                DrawSpeedLines(e.Graphics);
            }
        }

        private void DrawSpeedLines(Graphics g)
        {
            IWidgetTheme theme = ThemeFactory.GetTheme(_config.Theme);
            theme.DrawReadout(
                g,
                Size,
                _lastMetrics,
                _isLightTheme,
                _lastDpiScale,
                _config,
                _upText,
                _downText);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Right || e.Button == MouseButtons.Left)
            {
                ShowContextMenu();
            }
        }

        public void WakeMascot(MascotSpecies species, Action onPetted)
        {
            _aliveUntilUtc = DateTime.UtcNow.AddSeconds(20);
            if (_mascotOverlay != null && !_mascotOverlay.IsDisposed)
            {
                if (_mascotOverlay.Species == species)
                {
                    _mascotOverlay.TriggerBark();
                    return;
                }

                DismissMascot();
            }

            _mascotOverlay = new TrayMascotOverlay(_isLightTheme, _lastDpiScale, species, onPetted, OnMascotClosed);
            _mascotOverlay.ShowAnchoredTo(this);
        }

        public void DismissMascot()
        {
            if (_mascotOverlay != null && !_mascotOverlay.IsDisposed)
            {
                _mascotOverlay.Close();
                _mascotOverlay.Dispose();
                _mascotOverlay = null;
            }
        }

        private void OnMascotClosed()
        {
            _mascotOverlay = null;
        }

        private void ShowContextMenu()
        {
            DisposeActiveMenu();

            float dpiScale = _lastDpiScale > 0 ? _lastDpiScale : 1.0f;
            bool liveMascot = DateTime.UtcNow <= _aliveUntilUtc;
            _activeMenuSession = ContextMenuBuilder.Build(
                _config,
                _isLightTheme,
                dpiScale,
                _currentAdapterName,
                _onConfigChanged,
                OnScalePreview,
                _onExitRequested,
                liveMascot);

            ContextMenuBuilder.ShowAtWidget(_activeMenuSession, this, _watcher.Handle);
        }

        private void OnScalePreview(int pct)
        {
            EnsureDockedAndPositioned();
            Redraw();
        }

        private void DisposeActiveMenu()
        {
            if (_activeMenuSession != null)
            {
                _activeMenuSession.Dispose();
                _activeMenuSession = null;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposeActiveMenu();
                if (_mascotOverlay != null && !_mascotOverlay.IsDisposed)
                {
                    _mascotOverlay.Close();
                    _mascotOverlay.Dispose();
                    _mascotOverlay = null;
                }
                if (_toolTip != null)
                {
                    _toolTip.Dispose();
                }
            }
            base.Dispose(disposing);
        }
    }
}
