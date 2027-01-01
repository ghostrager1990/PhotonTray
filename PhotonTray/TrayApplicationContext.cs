using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PhotonTray
{
    public class TrayApplicationContext : ApplicationContext
    {
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        private readonly NotifyIcon _notifyIcon;
        private readonly Icon _appIcon;
        private readonly SliderPopupForm _popupForm;
        private readonly OptionsForm _optionsForm;
        private readonly OsdToastForm _osdToast;
        private readonly ContextMenuStrip _rightClickMenu;
        private readonly System.Windows.Forms.Timer _scheduleTimer;
        private string _lastSchedulePhase = string.Empty;

        public TrayApplicationContext()
        {
            _appIcon = CreateCrispTrayIcon();

            _popupForm = new SliderPopupForm();
            _optionsForm = new OptionsForm(RegisterAppHotkeys);
            _osdToast = new OsdToastForm();

            _rightClickMenu = new ContextMenuStrip();

            // Quick Brightness Presets submenu
            var presetsMenu = new ToolStripMenuItem("Presets");
            presetsMenu.DropDownItems.Add("Gaming (100%)", null, (s, e) => ApplyPreset("Gaming", 100));
            presetsMenu.DropDownItems.Add("Day (80%)", null, (s, e) => ApplyPreset("Day", 80));
            presetsMenu.DropDownItems.Add("Evening (50%)", null, (s, e) => ApplyPreset("Evening", 50));
            presetsMenu.DropDownItems.Add("Night (20%)", null, (s, e) => ApplyPreset("Night", 20));
            _rightClickMenu.Items.Add(presetsMenu);

            _rightClickMenu.Items.Add("Options", null, (s, e) => _optionsForm.ShowAtTaskbar());
            _rightClickMenu.Items.Add("Refresh Monitors", null, (s, e) =>
            {
                MonitorManager.GetPhysicalMonitors(forceRefresh: true);
                UpdateTrayTooltip();
            });
            _rightClickMenu.Items.Add(new ToolStripSeparator());

            _notifyIcon = new NotifyIcon
            {
                Icon = _appIcon,
                Text = "PhotonTray - Brightness & Contrast",
                Visible = true,
                ContextMenuStrip = _rightClickMenu
            };

            _rightClickMenu.Items.Add("Exit PhotonTray", null, (s, e) =>
            {
                _notifyIcon.Visible = false;
                Application.Exit();
            });

            _notifyIcon.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    _popupForm.ShowAtTaskbar();
                    UpdateTrayTooltip();
                }
            };

            // Optional Day/Night brightness auto-schedule checker (runs every 60s)
            _scheduleTimer = new System.Windows.Forms.Timer { Interval = 60_000 };
            _scheduleTimer.Tick += (s, e) => EvaluateSchedule();
            _scheduleTimer.Start();

            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            RegisterAppHotkeys();
            UpdateTrayTooltip();
        }

        private void EvaluateSchedule()
        {
            var settings = SettingsManager.Current;
            if (!settings.ScheduleEnabled)
            {
                _lastSchedulePhase = string.Empty;
                return;
            }

            if (!TimeSpan.TryParse(settings.DayTime, out var dayStart) ||
                !TimeSpan.TryParse(settings.NightTime, out var nightStart))
            {
                return;
            }

            var now = DateTime.Now.TimeOfDay;
            bool isDay = dayStart <= nightStart
                ? now >= dayStart && now < nightStart
                : now >= dayStart || now < nightStart;

            string phase = isDay ? "day" : "night";
            if (phase == _lastSchedulePhase) return;

            _lastSchedulePhase = phase;
            int target = Math.Clamp(isDay ? settings.DayBrightness : settings.NightBrightness, 0, 100);
            ApplyPreset(isDay ? "Day Schedule" : "Night Schedule", target);
        }

        private void ApplyPreset(string label, int brightnessPercent)
        {
            var monitors = MonitorManager.GetPhysicalMonitors();
            foreach (var mon in monitors)
            {
                if (!mon.Brightness.IsSupported) continue;
                uint clamped = (uint)Math.Clamp(brightnessPercent, (int)mon.Brightness.Min, (int)mon.Brightness.Max);
                MonitorManager.SetSetting(mon.PhysicalHandle, SettingType.Brightness, clamped, mon.Brightness.Min, mon.Brightness.Max);
                mon.Brightness.Current = clamped;
            }

            _osdToast.ShowToast(label, brightnessPercent);
            UpdateTrayTooltip();
        }

        private void OnDisplaySettingsChanged(object? sender, EventArgs e)
        {
            MonitorManager.GetPhysicalMonitors(forceRefresh: true);
            UpdateTrayTooltip();
        }

        private void UpdateTrayTooltip()
        {
            try
            {
                var monitors = MonitorManager.GetPhysicalMonitors();
                if (monitors.Count == 0)
                {
                    _notifyIcon.Text = "PhotonTray — No DDC/CI displays";
                    return;
                }

                var primary = monitors[0];
                string tip = $"PhotonTray — B: {primary.Brightness.Current}% | C: {primary.Contrast.Current}%";
                _notifyIcon.Text = tip.Length > 63 ? tip[..63] : tip;
            }
            catch { }
        }

        private static Icon CreateCrispTrayIcon()
        {
            const int size = 32;
            using var bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                float cx = size / 2f;
                float cy = size / 2f;

                using var rayPen = new Pen(Color.FromArgb(240, 240, 240), 2.2f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };

                for (int i = 0; i < 8; i++)
                {
                    double angle = i * Math.PI / 4.0;
                    float x1 = (float)(cx + Math.Cos(angle) * 7.5);
                    float y1 = (float)(cy + Math.Sin(angle) * 7.5);
                    float x2 = (float)(cx + Math.Cos(angle) * 13.5);
                    float y2 = (float)(cy + Math.Sin(angle) * 13.5);

                    g.DrawLine(rayPen, x1, y1, x2, y2);
                }

                using var coreBrush = new SolidBrush(Color.FromArgb(255, 255, 255));
                g.FillEllipse(coreBrush, cx - 5f, cy - 5f, 10f, 10f);
            }

            IntPtr hIcon = bmp.GetHicon();
            try
            {
                using var temp = Icon.FromHandle(hIcon);
                return (Icon)temp.Clone();
            }
            finally
            {
                DestroyIcon(hIcon);
            }
        }

        private void RegisterAppHotkeys()
        {
            HotkeyManager.ClearHotkeys();
            var settings = SettingsManager.Current;
            int step = settings.StepSize;

            Keys ParseKey(string keyStr)
            {
                if (string.IsNullOrEmpty(keyStr) || keyStr == "None") return Keys.None;
                Keys result = Keys.None;
                var parts = keyStr.Split(new[] { " + " }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var part in parts)
                {
                    if (part == "Ctrl") result |= Keys.Control;
                    else if (part == "Alt") result |= Keys.Alt;
                    else if (part == "Shift") result |= Keys.Shift;
                    else if (Enum.TryParse<Keys>(part, out var k)) result |= k;
                }
                return result;
            }

            void AdjustActive(SettingType type, int delta)
            {
                var monitors = MonitorManager.GetPhysicalMonitors();
                if (monitors.Count == 0) return;

                int idx = Math.Clamp(SettingsManager.Current.HotkeyTargetMonitorIndex, 0, monitors.Count - 1);
                var mon = monitors[idx];
                var caps = type == SettingType.Brightness ? mon.Brightness : mon.Contrast;
                if (!caps.IsSupported) return;

                uint target = (uint)Math.Clamp((int)caps.Current + delta, (int)caps.Min, (int)caps.Max);
                MonitorManager.SetSetting(mon.PhysicalHandle, type, target, caps.Min, caps.Max);
                caps.Current = target;

                _osdToast.ShowToast(type == SettingType.Brightness ? "Brightness" : "Contrast", (int)target);
                UpdateTrayTooltip();
            }

            void AdjustAll(SettingType type, int delta)
            {
                var monitors = MonitorManager.GetPhysicalMonitors();
                int lastTarget = 0;
                bool anyUpdated = false;

                foreach (var mon in monitors)
                {
                    var caps = type == SettingType.Brightness ? mon.Brightness : mon.Contrast;
                    if (!caps.IsSupported) continue;

                    uint target = (uint)Math.Clamp((int)caps.Current + delta, (int)caps.Min, (int)caps.Max);
                    MonitorManager.SetSetting(mon.PhysicalHandle, type, target, caps.Min, caps.Max);
                    caps.Current = target;
                    lastTarget = (int)target;
                    anyUpdated = true;
                }

                if (anyUpdated)
                {
                    _osdToast.ShowToast(type == SettingType.Brightness ? "All Displays Brightness" : "All Displays Contrast", lastTarget);
                    UpdateTrayTooltip();
                }
            }

            HotkeyManager.Register(ParseKey(settings.KeyBrightUp), () => AdjustActive(SettingType.Brightness, step));
            HotkeyManager.Register(ParseKey(settings.KeyBrightDown), () => AdjustActive(SettingType.Brightness, -step));
            HotkeyManager.Register(ParseKey(settings.KeyContrastUp), () => AdjustActive(SettingType.Contrast, step));
            HotkeyManager.Register(ParseKey(settings.KeyContrastDown), () => AdjustActive(SettingType.Contrast, -step));

            HotkeyManager.Register(ParseKey(settings.KeyAllBrightUp), () => AdjustAll(SettingType.Brightness, step));
            HotkeyManager.Register(ParseKey(settings.KeyAllBrightDown), () => AdjustAll(SettingType.Brightness, -step));
            HotkeyManager.Register(ParseKey(settings.KeyAllContrastUp), () => AdjustAll(SettingType.Contrast, step));
            HotkeyManager.Register(ParseKey(settings.KeyAllContrastDown), () => AdjustAll(SettingType.Contrast, -step));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _scheduleTimer.Stop();
                _scheduleTimer.Dispose();
                SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
                HotkeyManager.ClearHotkeys();
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
                _appIcon.Dispose();
                _rightClickMenu.Dispose();
                _osdToast.Dispose();
                _popupForm.Dispose();
                _optionsForm.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
