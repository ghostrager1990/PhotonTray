using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PhotonTray
{
    public static class ThemeHelper
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        // Windows 11 DWM Attribute Constants
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;

        // Backdrop Types: 2 = Mica, 3 = Acrylic, 4 = Mica Alt (Tabbed)
        private const int DWMSBT_TRANSIENTWINDOW = 3; // Acrylic blur suitable for flyouts
        private const int DWMWCP_ROUND = 2; // Standard Windows 11 rounded corners

        public static void ApplyWindows11Theme(Form form)
        {
            if (form.IsHandleCreated)
            {
                ApplyDwmAttributes(form.Handle);
            }
            else
            {
                form.HandleCreated += (s, e) => ApplyDwmAttributes(form.Handle);
            }

            // Dark semi-translucent styling
            form.BackColor = Color.FromArgb(28, 28, 30);
            form.ForeColor = Color.FromArgb(240, 240, 240);
            form.Font = new Font("Segoe UI Variable Display", 9f, FontStyle.Regular);

            // Paint a 1px subtle Windows 11 border
            form.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(55, 255, 255, 255), 1);
                e.Graphics.DrawRectangle(pen, 0, 0, form.Width - 1, form.Height - 1);
            };
        }

        private static void ApplyDwmAttributes(IntPtr handle)
        {
            try
            {
                int darkMode = 1;
                DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));

                int corner = DWMWCP_ROUND;
                DwmSetWindowAttribute(handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));

                int backdrop = DWMSBT_TRANSIENTWINDOW;
                DwmSetWindowAttribute(handle, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
            }
            catch
            {
                // Fallback gracefully on older OS versions
            }
        }
    }
}