using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PhotonTray
{
    public class FluentSlider : Control
    {
        private int _value = 0;
        private int _minimum = 0;
        private int _maximum = 100;
        private bool _isDragging = false;

        public event EventHandler? ValueChanged;
        public event EventHandler? Scroll;

        public int Minimum
        {
            get => _minimum;
            set { _minimum = value; Invalidate(); }
        }

        public int Maximum
        {
            get => _maximum;
            set { _maximum = value; Invalidate(); }
        }

        public int Value
        {
            get => _value;
            set
            {
                int clamped = Math.Clamp(value, _minimum, _maximum);
                if (_value != clamped)
                {
                    _value = clamped;
                    ValueChanged?.Invoke(this, EventArgs.Empty);
                    Invalidate();
                }
            }
        }

        public FluentSlider()
        {
            this.SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            this.BackColor = Color.Transparent;
            this.Size = new Size(260, 20);
            this.Cursor = Cursors.Hand;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _isDragging = true;
                UpdateValueFromMouse(e.X);
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_isDragging && e.Button == MouseButtons.Left)
            {
                UpdateValueFromMouse(e.X);
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _isDragging = false;
            base.OnMouseUp(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int deltaStep = e.Delta > 0 ? 2 : -2; // 2% step per scroll notch
            this.Value = Math.Clamp(this.Value + deltaStep, _minimum, _maximum);
        }

        private void UpdateValueFromMouse(int mouseX)
        {
            int trackPadding = 8;
            int trackWidth = this.Width - (trackPadding * 2);
            if (trackWidth <= 0) return;

            float ratio = Math.Clamp((float)(mouseX - trackPadding) / trackWidth, 0f, 1f);
            int newVal = (int)Math.Round(_minimum + (ratio * (_maximum - _minimum)));

            if (newVal != _value)
            {
                _value = newVal;
                Scroll?.Invoke(this, EventArgs.Empty);
                ValueChanged?.Invoke(this, EventArgs.Empty);
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int trackPadding = 8;
            int trackHeight = 4;
            int centerY = this.Height / 2;
            int trackWidth = this.Width - (trackPadding * 2);

            // Inactive Track background
            using var bgBrush = new SolidBrush(Color.FromArgb(60, 60, 65));
            using var bgPath = GetRoundedRectPath(new Rectangle(trackPadding, centerY - (trackHeight / 2), trackWidth, trackHeight), 2);
            g.FillPath(bgBrush, bgPath);

            // Active Track fill
            float progress = (_maximum > _minimum) ? (float)(_value - _minimum) / (_maximum - _minimum) : 0f;
            int fillWidth = (int)(progress * trackWidth);

            if (fillWidth > 0)
            {
                using var activeBrush = new SolidBrush(Color.FromArgb(0, 120, 212));
                using var activePath = GetRoundedRectPath(new Rectangle(trackPadding, centerY - (trackHeight / 2), fillWidth, trackHeight), 2);
                g.FillPath(activeBrush, activePath);
            }

            // Thumb (Circle cursor)
            int thumbRadius = 7;
            int thumbX = trackPadding + fillWidth;
            var thumbRect = new Rectangle(thumbX - thumbRadius, centerY - thumbRadius, thumbRadius * 2, thumbRadius * 2);

            using var thumbBrush = new SolidBrush(Color.FromArgb(250, 250, 250));
            g.FillEllipse(thumbBrush, thumbRect);

            using var thumbBorder = new Pen(Color.FromArgb(0, 120, 212), 2);
            g.DrawEllipse(thumbBorder, thumbRect);
        }

        private static GraphicsPath GetRoundedRectPath(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}