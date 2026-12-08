using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using ConCon.Core;
using ConCon.Platform;
using ConCon.Rendering;

namespace ConCon.UI
{
    internal sealed class TrayMascotOverlay : Form
    {
        private const int TickIntervalMs = 100;
        private const int StayDurationMs = 12000;

        private readonly ChibiPalette _palette;
        private readonly MascotSpecies _species;
        private readonly int _vocalAnimMs;
        private readonly int _px;
        private readonly Action _onPetted;
        private readonly Action _onClosed;
        private readonly Timer _timer;

        private int _elapsedMs;
        private int _vocalRemainingMs;
        private MascotPose _lastPose;
        private bool _hasRendered;
        private bool _closedNotified;

        public TrayMascotOverlay(bool isLightTheme, float dpiScale, MascotSpecies species, Action onPetted, Action onClosed)
        {
            float scale = dpiScale > 0 ? dpiScale : 1.0f;
            _palette = ChibiPalette.ForTheme(isLightTheme);
            _species = species;
            _vocalAnimMs = (species == MascotSpecies.Cat) ? 650 : 550;
            _px = Math.Max(2, (int)Math.Round(3.0f * scale));
            _onPetted = onPetted;
            _onClosed = onClosed;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(ChibiPixelArt.MascotWidth(_px) + 6 * _px, ChibiPixelArt.MascotHeight(_px) + 6 * _px);

            _timer = new Timer();
            _timer.Interval = TickIntervalMs;
            _timer.Tick += OnTimerTick;
        }

        public MascotSpecies Species
        {
            get { return _species; }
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
                cp.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW |
                              NativeMethods.WS_EX_NOACTIVATE |
                              NativeMethods.WS_EX_TOPMOST |
                              NativeMethods.WS_EX_LAYERED;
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

        public void ShowAnchoredTo(Control anchorWidget)
        {
            if (anchorWidget == null || anchorWidget.IsDisposed || IsDisposed)
            {
                return;
            }

            Point origin = anchorWidget.PointToScreen(Point.Empty);
            Screen screen = Screen.FromPoint(origin);
            Rectangle bounds = screen.Bounds;

            int x = origin.X + (anchorWidget.Width - Width) / 2;
            int y = origin.Y - Height - 2;
            if (y < bounds.Top)
            {
                y = origin.Y + anchorWidget.Height + 2;
            }

            if (x + Width > bounds.Right)
            {
                x = bounds.Right - Width;
            }
            if (x < bounds.Left)
            {
                x = bounds.Left;
            }
            if (y + Height > bounds.Bottom)
            {
                y = bounds.Bottom - Height;
            }
            if (y < bounds.Top)
            {
                y = bounds.Top;
            }

            if (!IsHandleCreated)
            {
                CreateHandle();
            }

            Location = new Point(x, y);
            NativeMethods.SetWindowPos(
                Handle,
                NativeMethods.HWND_TOPMOST,
                x,
                y,
                Width,
                Height,
                NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);

            _elapsedMs = 0;
            _vocalRemainingMs = _vocalAnimMs;
            _hasRendered = false;
            RenderCurrentFrame(true);
            _timer.Start();
        }

        public void TriggerBark()
        {
            if (IsDisposed)
            {
                return;
            }

            _elapsedMs = 0;
            _vocalRemainingMs = _vocalAnimMs;
            RenderCurrentFrame(true);
        }

        private void OnTimerTick(object sender, EventArgs e)
        {
            _elapsedMs += TickIntervalMs;
            if (_vocalRemainingMs > 0)
            {
                _vocalRemainingMs = Math.Max(0, _vocalRemainingMs - TickIntervalMs);
            }

            if (_elapsedMs >= StayDurationMs)
            {
                Dismiss();
                return;
            }

            RenderCurrentFrame(false);
        }

        private void RenderCurrentFrame(bool force)
        {
            if (!IsHandleCreated || IsDisposed || Width <= 0 || Height <= 0)
            {
                return;
            }

            Point center = new Point(Location.X + Width / 2, Location.Y + Height / 2);
            MascotPose pose = MascotPose.ComputeAlivePose(_elapsedMs, _vocalRemainingMs, center, Control.MousePosition, _species);
            if (!force && _hasRendered && pose.SameAs(_lastPose))
            {
                return;
            }

            _lastPose = pose;
            _hasRendered = true;

            using (Bitmap bmp = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.FromArgb(0, 0, 0, 0));
                    int mascotX = 3 * _px;
                    int mascotY = 3 * _px;
                    ChibiPixelArt.DrawMascot(g, mascotX, mascotY, _px, _palette, pose);

                    if (pose.ShowHeart)
                    {
                        int heartPx = Math.Max(1, _px / 2);
                        int heartX = Math.Min(Width - 7 * heartPx - 1, mascotX + ChibiPixelArt.MascotWidth(_px) - _px);
                        int heartY = Math.Max(1, mascotY - 6 * heartPx);
                        ChibiPixelArt.DrawHeart(g, heartX, heartY, heartPx, _palette.AccentPink, _palette.MascotHighlight);
                    }
                }

                PushLayeredBitmap(bmp);
            }
        }

        private void PushLayeredBitmap(Bitmap bmp)
        {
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

                NativeMethods.UpdateLayeredWindow(
                    Handle,
                    screenDc,
                    IntPtr.Zero,
                    ref size,
                    memDc,
                    ref srcPt,
                    0,
                    ref blend,
                    NativeMethods.ULW_ALPHA);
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

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left)
            {
                _elapsedMs = 0;
                _vocalRemainingMs = _vocalAnimMs;
                RenderCurrentFrame(true);
                if (_onPetted != null)
                {
                    _onPetted();
                }
            }
            else if (e.Button == MouseButtons.Right)
            {
                Dismiss();
            }
        }

        private void Dismiss()
        {
            if (_timer != null)
            {
                _timer.Stop();
            }

            if (!_closedNotified)
            {
                _closedNotified = true;
                if (_onClosed != null)
                {
                    _onClosed();
                }
            }

            if (!IsDisposed)
            {
                Close();
                Dispose();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_timer != null)
                {
                    _timer.Stop();
                    _timer.Dispose();
                }
                if (!_closedNotified)
                {
                    _closedNotified = true;
                    if (_onClosed != null)
                    {
                        _onClosed();
                    }
                }
            }
            base.Dispose(disposing);
        }
    }
}
