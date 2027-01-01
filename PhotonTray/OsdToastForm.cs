using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PhotonTray
{
    public class OsdToastForm : Form
    {
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_TRANSPARENT = 0x00000020;

        private readonly System.Windows.Forms.Timer _hideTimer;
        private string _label = "Brightness";
        private int _value = 0;

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_TRANSPARENT;
                return cp;
            }
        }

        public OsdToastForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            Size = new Size(230, 56);
            Opacity = 0.94;

            ThemeHelper.ApplyWindows11Theme(this);

            _hideTimer = new System.Windows.Forms.Timer { Interval = 1400 };
            _hideTimer.Tick += (s, e) =>
            {
                _hideTimer.Stop();
                Hide();
            };
        }

        public void ShowToast(string label, int value)
        {
            _label = label;
            _value = Math.Clamp(value, 0, 100);

            var screen = Screen.FromPoint(Cursor.Position);
            var area = screen.WorkingArea;
            Location = new Point(
                area.Left + (area.Width - Width) / 2,
                area.Bottom - Height - 42);

            Invalidate();
            if (!Visible) Show();

            _hideTimer.Stop();
            _hideTimer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Color.FromArgb(28, 28, 30));

            using var borderPen = new Pen(Color.FromArgb(70, 255, 255, 255), 1);
            e.Graphics.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);

            using var titleFont = new Font("Segoe UI Variable Text", 9.5f, FontStyle.Regular);
            using var valFont = new Font("Segoe UI Variable Text", 9.5f, FontStyle.Bold);
            using var textBrush = new SolidBrush(Color.FromArgb(240, 240, 240));
            using var accentBrush = new SolidBrush(Color.FromArgb(0, 120, 212));
            using var trackBrush = new SolidBrush(Color.FromArgb(60, 255, 255, 255));

            e.Graphics.DrawString(_label, titleFont, textBrush, 14, 10);

            string pct = $"{_value}%";
            var pctSize = e.Graphics.MeasureString(pct, valFont);
            e.Graphics.DrawString(pct, valFont, textBrush, Width - pctSize.Width - 14, 10);

            int barX = 14;
            int barY = 36;
            int barW = Width - 28;
            int barH = 6;

            e.Graphics.FillRectangle(trackBrush, barX, barY, barW, barH);
            int fillW = (int)Math.Round(barW * (_value / 100.0));
            if (fillW > 0)
            {
                e.Graphics.FillRectangle(accentBrush, barX, barY, fillW, barH);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _hideTimer.Stop();
                _hideTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
