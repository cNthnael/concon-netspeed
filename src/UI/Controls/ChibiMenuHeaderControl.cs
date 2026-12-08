using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using ConCon.Core;
using ConCon.Rendering;

namespace ConCon.UI.Controls
{
    internal sealed class ChibiMenuHeaderControl : Control
    {
        private readonly ChibiPalette _palette;
        private readonly string _adapterName;
        private readonly int _px;
        private readonly float _dpiScale;
        private bool _liveMode;
        private Timer _animTimer;
        private int _elapsedMs;
        private MascotPose _pose = MascotPose.Neutral;
        private bool _quietMode;
        private Action _onLogoTripleClick;
        private int _logoClickCount;
        private int _lastLogoClickTick;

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

        internal bool IsQuietMode
        {
            get { return _quietMode; }
        }

        internal MascotPose CurrentPose
        {
            get { return _pose; }
        }

        public void ConfigureHiddenToggle(bool quietMode, Action onLogoTripleClick)
        {
            _quietMode = quietMode;
            _onLogoTripleClick = onLogoTripleClick;

            if (_quietMode)
            {
                StopLiveTimer();
                _pose = MascotPose.Neutral;
                _pose.Blink = true;
                Invalidate();
            }
        }

        public void EnableLiveMode()
        {
            if (_quietMode || _liveMode || IsDisposed)
            {
                return;
            }

            _liveMode = true;
            _elapsedMs = 0;
            _animTimer = new Timer();
            _animTimer.Interval = 100;
            _animTimer.Tick += OnAnimTick;
            _animTimer.Start();
        }

        private void StopLiveTimer()
        {
            _liveMode = false;
            if (_animTimer != null)
            {
                _animTimer.Stop();
                _animTimer.Dispose();
                _animTimer = null;
            }
        }

        private Rectangle GetMascotHitRect()
        {
            int padX = (int)Math.Round(6 * _dpiScale);
            int mascotW = ChibiPixelArt.MascotWidth(_px);
            int mascotH = ChibiPixelArt.MascotHeight(_px);
            int mascotY = Math.Max(_liveMode ? (_px * 2) : 1, (Height - mascotH - _px) / 2);
            return new Rectangle(padX - 2, mascotY - 2, mascotW + 4, mascotH + 4);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && GetMascotHitRect().Contains(e.Location))
            {
                RegisterLogoClick(Environment.TickCount);
            }
        }

        internal bool RegisterLogoClick(int tickMs)
        {
            int maxGapMs = Math.Max(600, SystemInformation.DoubleClickTime + 150);
            if (_logoClickCount > 0 && unchecked(tickMs - _lastLogoClickTick) <= maxGapMs)
            {
                _logoClickCount++;
            }
            else
            {
                _logoClickCount = 1;
            }

            _lastLogoClickTick = tickMs;
            if (_logoClickCount >= 3)
            {
                _logoClickCount = 0;
                _quietMode = !_quietMode;
                if (_quietMode)
                {
                    StopLiveTimer();
                    _pose = MascotPose.Neutral;
                    _pose.Blink = true;
                }
                else
                {
                    _pose = MascotPose.Neutral;
                }

                Invalidate();
                if (_onLogoTripleClick != null)
                {
                    _onLogoTripleClick();
                }
                return true;
            }

            return false;
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            _elapsedMs += 100;
            int padX = (int)Math.Round(6 * _dpiScale);
            int mascotW = ChibiPixelArt.MascotWidth(_px);
            int mascotH = ChibiPixelArt.MascotHeight(_px);
            int mascotY = Math.Max(_px * 2, (Height - mascotH - _px) / 2);

            Point center = PointToScreen(new Point(padX + mascotW / 2, mascotY + mascotH / 2));
            MascotPose nextPose = MascotPose.ComputeAlivePose(_elapsedMs, 0, center, Control.MousePosition, MascotSpecies.Dog);
            nextPose.HeadBobY = 0;
            nextPose.ShowHeart = false;
            if (!nextPose.SameAs(_pose))
            {
                _pose = nextPose;
                Invalidate();
            }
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
            using (Font titleFont = EmbeddedFonts.CreatePixelFont(12.5f * _dpiScale, FontStyle.Regular))
            using (Font subFont = new Font("Consolas", 7.5f, FontStyle.Regular))
            using (StringFormat fmt = new StringFormat(StringFormatFlags.NoWrap))
            {
                fmt.Trimming = StringTrimming.EllipsisCharacter;
                g.FillRectangle(bgBrush, ClientRectangle);

                int padX = (int)Math.Round(6 * _dpiScale);
                int mascotW = ChibiPixelArt.MascotWidth(_px);
                int mascotH = ChibiPixelArt.MascotHeight(_px);
                int mascotY = Math.Max(_liveMode ? (_px * 2) : 1, (Height - mascotH - _px) / 2);

                ChibiPixelArt.DrawMascot(g, padX, mascotY, _px, _palette, _pose);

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

        protected override void Dispose(bool disposing)
        {
            if (disposing && _animTimer != null)
            {
                _animTimer.Stop();
                _animTimer.Dispose();
                _animTimer = null;
            }
            base.Dispose(disposing);
        }
    }
}
