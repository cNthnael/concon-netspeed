using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using ConCon.Core;

namespace ConCon.UI.Controls
{
    internal sealed class SliderStyle
    {
        public Color Background;
        public Color Text;
        public Color Accent;
        public Color Trough;
        public Color Border;
        public Color Ticks;
        public Color ThumbFill;
        public Color ThumbBorder;
        public Color ThumbBorderActive;
        public string FontFamily;
    }

    internal sealed class SizeSliderControl : Control
    {
        private readonly SliderStyle _style;
        private readonly float _dpiScale;
        private readonly int _px;
        private readonly Action<int> _onValueChanged;
        private readonly Action<int> _onValueCommitted;

        private int _percent;
        private bool _dragging;
        private bool _hovered;

        public SizeSliderControl(
            SliderStyle style,
            float dpiScale,
            int initialPercent,
            int minWidth,
            Action<int> onValueChanged,
            Action<int> onValueCommitted)
        {
            _style = style;
            _dpiScale = dpiScale > 0 ? dpiScale : 1.0f;
            _px = Math.Max(2, (int)Math.Round(2.0f * _dpiScale));
            _percent = ClampPercent(initialPercent);
            _onValueChanged = onValueChanged;
            _onValueCommitted = onValueCommitted;

            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            TabStop = false;
            Cursor = Cursors.Hand;

            int h = Math.Max(34, (int)Math.Round(34 * _dpiScale));
            int w = Math.Max(minWidth, (int)Math.Round(188 * _dpiScale));
            Size = new Size(w, h);
        }

        private static int ClampPercent(int value)
        {
            if (value < AppConfig.MinScalePercent)
            {
                return AppConfig.MinScalePercent;
            }
            if (value > AppConfig.MaxScalePercent)
            {
                return AppConfig.MaxScalePercent;
            }
            return value;
        }

        private void GetTrackBounds(out int trackLeft, out int trackW, out int trackY, out int trackH)
        {
            int padX = (int)Math.Round(8 * _dpiScale);
            trackLeft = padX;
            trackW = Math.Max(20, Width - padX * 2);
            trackH = Math.Max(6, _px * 3);
            trackY = Height - trackH - (int)Math.Round(6 * _dpiScale);
        }

        private void UpdateFromMouseX(int mouseX)
        {
            int trackLeft;
            int trackW;
            int trackY;
            int trackH;
            GetTrackBounds(out trackLeft, out trackW, out trackY, out trackH);

            int clampedX = Math.Max(trackLeft, Math.Min(trackLeft + trackW, mouseX));
            float ratio = (float)(clampedX - trackLeft) / (float)trackW;
            int next = ClampPercent(AppConfig.MinScalePercent + (int)Math.Round(ratio * (AppConfig.MaxScalePercent - AppConfig.MinScalePercent)));

            if (next != _percent)
            {
                _percent = next;
                Invalidate();
                if (_onValueChanged != null)
                {
                    _onValueChanged(_percent);
                }
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                Capture = true;
                UpdateFromMouseX(e.X);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_hovered)
            {
                _hovered = true;
                Invalidate();
            }
            if (_dragging)
            {
                UpdateFromMouseX(e.X);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging && e.Button == MouseButtons.Left)
            {
                _dragging = false;
                Capture = false;
                UpdateFromMouseX(e.X);
                Invalidate();
                if (_onValueCommitted != null)
                {
                    _onValueCommitted(_percent);
                }
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hovered && !_dragging)
            {
                _hovered = false;
                Invalidate();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            // rave was here. scroll to resize.
            int step = e.Delta > 0 ? 5 : -5;
            int next = ClampPercent(_percent + step);
            if (next != _percent)
            {
                _percent = next;
                Invalidate();
                if (_onValueChanged != null)
                {
                    _onValueChanged(_percent);
                }
                if (_onValueCommitted != null)
                {
                    _onValueCommitted(_percent);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.None;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            int padX = (int)Math.Round(8 * _dpiScale);
            int trackLeft;
            int trackW;
            int trackY;
            int trackH;
            GetTrackBounds(out trackLeft, out trackW, out trackY, out trackH);

            Color activeThumbBorder = (_hovered || _dragging) ? _style.ThumbBorderActive : _style.ThumbBorder;

            using (SolidBrush bgBrush = new SolidBrush(_style.Background))
            using (SolidBrush textBrush = new SolidBrush(_style.Text))
            using (SolidBrush pctBrush = new SolidBrush(_style.Accent))
            using (SolidBrush troughBrush = new SolidBrush(_style.Trough))
            using (SolidBrush borderBrush = new SolidBrush(_style.Border))
            using (SolidBrush dotBrush = new SolidBrush(_style.Ticks))
            using (SolidBrush thumbFill = new SolidBrush(_style.ThumbFill))
            using (SolidBrush thumbBorder = new SolidBrush(activeThumbBorder))
            using (Font labelFont = new Font(_style.FontFamily, 8.5f, FontStyle.Regular))
            using (Font pctFont = new Font(_style.FontFamily, 8.5f, FontStyle.Bold))
            using (StringFormat leftFmt = new StringFormat(StringFormatFlags.NoWrap))
            using (StringFormat rightFmt = new StringFormat(StringFormatFlags.NoWrap))
            {
                g.FillRectangle(bgBrush, ClientRectangle);

                leftFmt.Alignment = StringAlignment.Near;
                rightFmt.Alignment = StringAlignment.Far;

                int labelY = (int)Math.Round(2 * _dpiScale);
                int labelH = Math.Max(12, trackY - labelY - 2);
                Rectangle labelRect = new Rectangle(padX, labelY, Math.Max(10, Width - padX * 2), labelH);

                g.DrawString("Size", labelFont, textBrush, labelRect, leftFmt);
                g.DrawString(string.Format("{0}%", _percent), pctFont, pctBrush, labelRect, rightFmt);

                int t = Math.Max(1, _px / 2);
                g.FillRectangle(borderBrush, trackLeft, trackY, trackW, trackH);
                g.FillRectangle(troughBrush, trackLeft + t, trackY + t, Math.Max(1, trackW - t * 2), Math.Max(1, trackH - t * 2));

                float ratio = (float)(_percent - AppConfig.MinScalePercent) / (float)(AppConfig.MaxScalePercent - AppConfig.MinScalePercent);
                int fillW = Math.Max(0, (int)Math.Round((trackW - t * 2) * ratio));
                if (fillW > 0)
                {
                    g.FillRectangle(pctBrush, trackLeft + t, trackY + t, fillW, Math.Max(1, trackH - t * 2));
                }

                // Ticks at 50%, 75%, 100%
                int tickY = trackY + trackH + 1;
                if (tickY + t <= Height)
                {
                    g.FillRectangle(dotBrush, trackLeft, tickY, t, t);
                    g.FillRectangle(dotBrush, trackLeft + trackW / 2, tickY, t, t);
                    g.FillRectangle(dotBrush, trackLeft + trackW - t, tickY, t, t);
                }

                int thumbW = Math.Max(8, _px * 4);
                int thumbH = trackH + _px * 2;
                int thumbX = trackLeft + (int)Math.Round((trackW - thumbW) * ratio);
                int thumbY = trackY - _px;

                g.FillRectangle(thumbBorder, thumbX, thumbY, thumbW, thumbH);
                g.FillRectangle(thumbFill, thumbX + t, thumbY + t, Math.Max(1, thumbW - t * 2), Math.Max(1, thumbH - t * 2));
            }
        }
    }
}
