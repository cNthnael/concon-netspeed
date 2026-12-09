using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using ConCon.Core;
using ConCon.Platform;
using ConCon.Rendering;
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

        private bool _hasMetricsCache;
        private int _metricsBarThickness;
        private float _metricsDpiScale;
        private ThemeMode _metricsTheme;
        private SpeedUnit _metricsUnit;
        private int _metricsScalePercent;
        private int _metricsUpLen;
        private int _metricsDownLen;

        private bool _hasRenderedOnce;
        private string _renderedUp;
        private string _renderedDown;
        private ThemeMode _renderedTheme;
        private bool _renderedLight;
        private int _renderedW;
        private int _renderedH;
        private int _renderedScale;
        private Bitmap _surfaceBitmap;
        private bool _isDockedVisible;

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
            Location = new Point(-32000, -32000);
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
                System.Text.StringBuilder tipBuilder = new System.Text.StringBuilder();
                tipBuilder.Append(name);
                tipBuilder.Append("\r\nUp: ");
                tipBuilder.Append(_upText);
                tipBuilder.Append("  Down: ");
                tipBuilder.Append(_downText);

                if (sample.PeakUploadBytesPerSec > 0 || sample.PeakDownloadBytesPerSec > 0)
                {
                    tipBuilder.AppendFormat(
                        "\r\nPeak: \u2191 {0}  \u2193 {1}",
                        NetworkMonitor.FormatSpeed(sample.PeakUploadBytesPerSec, _config.Unit),
                        NetworkMonitor.FormatSpeed(sample.PeakDownloadBytesPerSec, _config.Unit));
                }

                if (sample.SessionBytesSent > 0 || sample.SessionBytesReceived > 0)
                {
                    tipBuilder.AppendFormat(
                        "\r\nSession: \u2191 {0}  \u2193 {1}",
                        NetworkMonitor.FormatBytes(sample.SessionBytesSent),
                        NetworkMonitor.FormatBytes(sample.SessionBytesReceived));
                }

                tip = tipBuilder.ToString();
            }
            else
            {
                if (sample != null && (sample.SessionBytesSent > 0 || sample.SessionBytesReceived > 0))
                {
                    tip = string.Format(
                        "{0}\r\nDisconnected\r\nSession: \u2191 {1}  \u2193 {2}",
                        name,
                        NetworkMonitor.FormatBytes(sample.SessionBytesSent),
                        NetworkMonitor.FormatBytes(sample.SessionBytesReceived));
                }
                else
                {
                    tip = string.Format("{0}\r\nDisconnected", name);
                }
            }

            if (!string.Equals(_lastToolTipText, tip, StringComparison.Ordinal))
            {
                _lastToolTipText = tip;
                _toolTip.SetToolTip(this, tip);
            }

            EnsureDockedAndPositioned();
            Redraw(false);
        }

        public void ForceRedock()
        {
            _docker.Reset();
            _hasMetricsCache = false;
            _hasRenderedOnce = false;
            RefreshTheme();
            EnsureDockedAndPositioned();
            Redraw(true);
        }

        private void HideDockedWindow()
        {
            if (IsHandleCreated)
            {
                NativeMethods.ShowWindow(Handle, NativeMethods.SW_HIDE);
            }
            _isDockedVisible = false;
            _hasRenderedOnce = false;
        }

        public void EnsureDockedAndPositioned()
        {
            IntPtr shellTrayWnd;
            TaskbarGeometry geom;
            if (!_docker.TryGetGeometry(out shellTrayWnd, out geom))
            {
                HideDockedWindow();
                return;
            }

            if (!IsHandleCreated)
            {
                CreateHandle();
            }

            _lastDpiScale = geom.DpiScale;
            IWidgetTheme theme = ThemeFactory.GetTheme(_config.Theme);

            string sampleText = ReadoutTextRenderer.GetSampleTextForUnit(_config.Unit);
            int effUpLen = (_upText.Length > sampleText.Length) ? _upText.Length : 0;
            int effDownLen = (_downText.Length > sampleText.Length) ? _downText.Length : 0;

            bool metricsValid = _hasMetricsCache &&
                                _lastMetrics != null &&
                                _metricsBarThickness == geom.BarThickness &&
                                Math.Abs(_metricsDpiScale - geom.DpiScale) < 0.001f &&
                                _metricsTheme == _config.Theme &&
                                _metricsUnit == _config.Unit &&
                                _metricsScalePercent == _config.ScalePercent &&
                                _metricsUpLen == effUpLen &&
                                _metricsDownLen == effDownLen;

            if (!metricsValid)
            {
                _lastMetrics = theme.MeasureReadout(geom.BarThickness, geom.DpiScale, _config, _upText, _downText);
                _hasMetricsCache = true;
                _metricsBarThickness = geom.BarThickness;
                _metricsDpiScale = geom.DpiScale;
                _metricsTheme = _config.Theme;
                _metricsUnit = _config.Unit;
                _metricsScalePercent = _config.ScalePercent;
                _metricsUpLen = effUpLen;
                _metricsDownLen = effDownLen;
            }

            bool redockedOrShown;
            bool docked = _docker.DockAndPosition(
                Handle,
                shellTrayWnd,
                geom,
                _lastMetrics.WidgetWidth,
                _lastMetrics.WidgetHeight,
                _isDockedVisible,
                out redockedOrShown);

            if (!docked)
            {
                HideDockedWindow();
                return;
            }

            _isDockedVisible = true;
            if (redockedOrShown)
            {
                _hasRenderedOnce = false;
            }
        }

        private void Redraw(bool force)
        {
            if (_docker.DockedShellHandle == IntPtr.Zero ||
                !_isDockedVisible ||
                !IsHandleCreated ||
                !NativeMethods.IsWindowVisible(Handle) ||
                Width <= 0 ||
                Height <= 0)
            {
                return;
            }

            if (!force &&
                _hasRenderedOnce &&
                string.Equals(_renderedUp, _upText, StringComparison.Ordinal) &&
                string.Equals(_renderedDown, _downText, StringComparison.Ordinal) &&
                _renderedTheme == _config.Theme &&
                _renderedLight == _isLightTheme &&
                _renderedW == Width &&
                _renderedH == Height &&
                _renderedScale == _config.ScalePercent)
            {
                return;
            }

            _hasRenderedOnce = true;
            _renderedUp = _upText;
            _renderedDown = _downText;
            _renderedTheme = _config.Theme;
            _renderedLight = _isLightTheme;
            _renderedW = Width;
            _renderedH = Height;
            _renderedScale = _config.ScalePercent;

            if (_layeredFallback)
            {
                Invalidate();
                return;
            }

            RenderLayered();
        }

        private void RenderLayered()
        {
            if (_surfaceBitmap == null || _surfaceBitmap.Width != Width || _surfaceBitmap.Height != Height)
            {
                if (_surfaceBitmap != null)
                {
                    _surfaceBitmap.Dispose();
                }
                _surfaceBitmap = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
            }

            using (Graphics g = Graphics.FromImage(_surfaceBitmap))
            {
                // Alpha=1 keeps the background visually transparent while receiving mouse clicks/hover.
                // rave was here.
                g.Clear(Color.FromArgb(1, 0, 0, 0));
                DrawSpeedLines(g);
            }

            if (!LayeredWindowHelper.PushBitmap(Handle, _surfaceBitmap))
            {
                SwitchToOpaqueFallback();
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
            NativeMethods.TrimWorkingSet();
        }

        private void ShowContextMenu()
        {
            DisposeActiveMenu();

            float dpiScale = _lastDpiScale > 0 ? _lastDpiScale : 1.0f;
            bool liveMascot = (!_config.QuietMode && DateTime.UtcNow <= _aliveUntilUtc);
            _activeMenuSession = ContextMenuBuilder.Build(
                _config,
                _isLightTheme,
                dpiScale,
                _currentAdapterName,
                _onConfigChanged,
                OnScalePreview,
                _onExitRequested,
                liveMascot,
                OnLogoTripleClicked);

            MenuSession session = _activeMenuSession;
            session.Menu.Closed += delegate
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    try
                    {
                        BeginInvoke(new MethodInvoker(delegate
                        {
                            if (_activeMenuSession == session)
                            {
                                _activeMenuSession = null;
                            }
                            session.Dispose();
                            NativeMethods.TrimWorkingSet();
                        }));
                    }
                    catch
                    {
                    }
                }
            };

            ContextMenuBuilder.ShowAtWidget(_activeMenuSession, this, _watcher.Handle);
        }

        private void OnLogoTripleClicked()
        {
            _config.QuietMode = !_config.QuietMode;
            _config.Save();
            if (_config.QuietMode)
            {
                _aliveUntilUtc = DateTime.MinValue;
                DismissMascot();
            }
        }

        private void OnScalePreview(int pct)
        {
            EnsureDockedAndPositioned();
            Redraw(true);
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
                if (_surfaceBitmap != null)
                {
                    _surfaceBitmap.Dispose();
                    _surfaceBitmap = null;
                }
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
