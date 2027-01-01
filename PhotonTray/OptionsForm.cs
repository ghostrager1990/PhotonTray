using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace PhotonTray
{
    public class OptionsForm : Form
    {
        private readonly Panel _scrollPanel;
        private readonly CheckBox _chkStartup;
        private readonly NumericUpDown _numStep;
        private readonly CheckBox _chkSchedule;
        private readonly TextBox _txtDayTime;
        private readonly NumericUpDown _numDayBright;
        private readonly TextBox _txtNightTime;
        private readonly NumericUpDown _numNightBright;
        private ComboBox? _cbTargetMonitor;
        private readonly Dictionary<string, (TextBox Box, Action<string> Setter, string DefaultVal)> _binders = new();
        private readonly Action _onSavedCallback;

        public OptionsForm(Action onSavedCallback)
        {
            _onSavedCallback = onSavedCallback;

            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;
            this.ShowInTaskbar = false;
            this.TopMost = true;

            // Apply Windows 11 Acrylic/Mica Backdrop & Dark Theme
            ThemeHelper.ApplyWindows11Theme(this);

            _scrollPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(14),
                BackColor = Color.Transparent
            };
            this.Controls.Add(_scrollPanel);

            // Startup Checkbox
            _chkStartup = new CheckBox
            {
                Text = "Start with Windows",
                AutoSize = true,
                Location = new Point(16, 14),
                ForeColor = Color.White,
                Font = new Font("Segoe UI Variable Text", 9f),
                Cursor = Cursors.Hand,
                Checked = SettingsManager.IsStartWithWindows()
            };
            _scrollPanel.Controls.Add(_chkStartup);

            // Step Size Box
            var lblStep = new Label
            {
                Text = "Shortcut step (%):",
                Location = new Point(16, 44),
                AutoSize = true,
                ForeColor = Color.FromArgb(220, 220, 220)
            };
            _scrollPanel.Controls.Add(lblStep);

            _numStep = new NumericUpDown
            {
                Location = new Point(144, 42),
                Width = 60,
                Minimum = 1,
                Maximum = 50,
                Value = Math.Clamp(SettingsManager.Current.StepSize, 1, 50),
                BackColor = Color.FromArgb(38, 38, 42),
                ForeColor = Color.White
            };
            _scrollPanel.Controls.Add(_numStep);

            // Auto-Schedule section
            _chkSchedule = new CheckBox
            {
                Text = "Enable Day / Night schedule",
                AutoSize = true,
                Location = new Point(16, 74),
                ForeColor = Color.White,
                Font = new Font("Segoe UI Variable Text", 9f),
                Cursor = Cursors.Hand,
                Checked = SettingsManager.Current.ScheduleEnabled
            };
            _scrollPanel.Controls.Add(_chkSchedule);

            var lblDay = new Label { Text = "Day:", Location = new Point(16, 102), AutoSize = true, ForeColor = Color.FromArgb(200, 200, 200) };
            _txtDayTime = new TextBox { Text = SettingsManager.Current.DayTime, Location = new Point(54, 100), Width = 54, BackColor = Color.FromArgb(38, 38, 42), ForeColor = Color.White, TextAlign = HorizontalAlignment.Center };
            _numDayBright = new NumericUpDown { Location = new Point(114, 100), Width = 52, Minimum = 0, Maximum = 100, Value = Math.Clamp(SettingsManager.Current.DayBrightness, 0, 100), BackColor = Color.FromArgb(38, 38, 42), ForeColor = Color.White };
            _scrollPanel.Controls.Add(lblDay);
            _scrollPanel.Controls.Add(_txtDayTime);
            _scrollPanel.Controls.Add(_numDayBright);

            var lblNight = new Label { Text = "Night:", Location = new Point(182, 102), AutoSize = true, ForeColor = Color.FromArgb(200, 200, 200) };
            _txtNightTime = new TextBox { Text = SettingsManager.Current.NightTime, Location = new Point(226, 100), Width = 54, BackColor = Color.FromArgb(38, 38, 42), ForeColor = Color.White, TextAlign = HorizontalAlignment.Center };
            _numNightBright = new NumericUpDown { Location = new Point(286, 100), Width = 52, Minimum = 0, Maximum = 100, Value = Math.Clamp(SettingsManager.Current.NightBrightness, 0, 100), BackColor = Color.FromArgb(38, 38, 42), ForeColor = Color.White };
            _scrollPanel.Controls.Add(lblNight);
            _scrollPanel.Controls.Add(_txtNightTime);
            _scrollPanel.Controls.Add(_numNightBright);

            var sep = new Panel { Location = new Point(16, 134), Size = new Size(345, 1), BackColor = Color.FromArgb(50, 255, 255, 255) };
            _scrollPanel.Controls.Add(sep);

            BuildHotkeyRows();
        }

        public void ShowAtTaskbar()
        {
            PositionAboveTaskbar();
            this.Show();
            this.Activate();
        }

        private void BuildHotkeyRows()
        {
            var monitors = MonitorManager.GetPhysicalMonitors();
            bool isMultiMon = monitors.Count > 1;
            bool hasSharpness = false;

            int y = 144;

            if (isMultiMon)
            {
                var lblTarget = new Label
                {
                    Text = "Hotkey target:",
                    Location = new Point(16, y + 4),
                    Width = 115,
                    AutoSize = false,
                    ForeColor = Color.FromArgb(220, 220, 220)
                };
                _scrollPanel.Controls.Add(lblTarget);

                _cbTargetMonitor = new ComboBox
                {
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    BackColor = Color.FromArgb(38, 38, 42),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Location = new Point(135, y + 1),
                    Width = 228
                };
                foreach (var mon in monitors)
                {
                    _cbTargetMonitor.Items.Add(string.IsNullOrWhiteSpace(mon.Description) ? "Generic Monitor" : mon.Description);
                }
                _cbTargetMonitor.SelectedIndex = Math.Clamp(SettingsManager.Current.HotkeyTargetMonitorIndex, 0, monitors.Count - 1);
                _scrollPanel.Controls.Add(_cbTargetMonitor);
                y += 32;
            }

            void AddKeyBinder(string title, string currentVal, Action<string> setter)
            {
                var lbl = new Label
                {
                    Text = title,
                    Location = new Point(16, y + 4),
                    Width = 115,
                    AutoSize = false,
                    ForeColor = Color.FromArgb(220, 220, 220)
                };
                _scrollPanel.Controls.Add(lbl);

                var txt = new TextBox
                {
                    Text = currentVal,
                    Location = new Point(135, y + 2),
                    Width = 125,
                    ReadOnly = true,
                    BackColor = Color.FromArgb(38, 38, 42),
                    ForeColor = Color.White,
                    TextAlign = HorizontalAlignment.Center
                };

                bool isListening = false;
                string committedKey = currentVal;

                txt.KeyDown += (s, e) =>
                {
                    if (!isListening) return;
                    e.SuppressKeyPress = true;

                    if (e.KeyCode == Keys.Escape)
                    {
                        txt.Text = committedKey;
                        txt.BackColor = Color.FromArgb(38, 38, 42);
                        isListening = false;
                        return;
                    }

                    string str = "";
                    if (e.Control) str += "Ctrl + ";
                    if (e.Alt) str += "Alt + ";
                    if (e.Shift) str += "Shift + ";

                    bool isModifierOnly = e.KeyCode == Keys.ControlKey || e.KeyCode == Keys.ShiftKey || e.KeyCode == Keys.Menu;

                    if (isModifierOnly)
                    {
                        txt.Text = str + "...";
                    }
                    else
                    {
                        txt.Text = str + e.KeyCode.ToString();
                        committedKey = txt.Text;
                        txt.BackColor = Color.FromArgb(38, 38, 42);
                        isListening = false;
                    }
                };

                txt.KeyUp += (s, e) =>
                {
                    if (isListening && txt.Text.EndsWith("..."))
                    {
                        txt.Text = "Press Keys...";
                    }
                };

                _scrollPanel.Controls.Add(txt);

                var btnSet = new Button
                {
                    Text = "Set",
                    Location = new Point(268, y),
                    Size = new Size(42, 24),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(0, 120, 212), // Windows 11 Accent Blue
                    ForeColor = Color.White,
                    Cursor = Cursors.Hand
                };
                btnSet.FlatAppearance.BorderSize = 0;
                btnSet.Click += (s, e) =>
                {
                    isListening = true;
                    txt.Text = "Press Keys...";
                    txt.BackColor = Color.FromArgb(50, 50, 56);
                    txt.Focus();
                };
                _scrollPanel.Controls.Add(btnSet);

                var btnReset = new Button
                {
                    Text = "Reset",
                    Location = new Point(316, y),
                    Size = new Size(48, 24),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(48, 48, 52),
                    ForeColor = Color.Gainsboro,
                    Cursor = Cursors.Hand
                };
                btnReset.FlatAppearance.BorderSize = 0;
                btnReset.Click += (s, e) =>
                {
                    isListening = false;
                    committedKey = "None";
                    txt.Text = "None";
                    txt.BackColor = Color.FromArgb(38, 38, 42);
                };
                _scrollPanel.Controls.Add(btnReset);

                _binders[title] = (txt, setter, currentVal);
                y += 32;
            }

            AddKeyBinder("Brightness +", SettingsManager.Current.KeyBrightUp, v => SettingsManager.Current.KeyBrightUp = v);
            AddKeyBinder("Brightness -", SettingsManager.Current.KeyBrightDown, v => SettingsManager.Current.KeyBrightDown = v);
            AddKeyBinder("Contrast +", SettingsManager.Current.KeyContrastUp, v => SettingsManager.Current.KeyContrastUp = v);
            AddKeyBinder("Contrast -", SettingsManager.Current.KeyContrastDown, v => SettingsManager.Current.KeyContrastDown = v);

            if (hasSharpness)
            {
                AddKeyBinder("Sharpness +", SettingsManager.Current.KeySharpUp, v => SettingsManager.Current.KeySharpUp = v);
                AddKeyBinder("Sharpness -", SettingsManager.Current.KeySharpDown, v => SettingsManager.Current.KeySharpDown = v);
            }

            if (isMultiMon)
            {
                y += 6;
                var allSep = new Panel { Location = new Point(16, y), Size = new Size(345, 1), BackColor = Color.FromArgb(50, 255, 255, 255) };
                _scrollPanel.Controls.Add(allSep);
                y += 10;

                AddKeyBinder("Brightness ALL +", SettingsManager.Current.KeyAllBrightUp, v => SettingsManager.Current.KeyAllBrightUp = v);
                AddKeyBinder("Brightness ALL -", SettingsManager.Current.KeyAllBrightDown, v => SettingsManager.Current.KeyAllBrightDown = v);
                AddKeyBinder("Contrast ALL +", SettingsManager.Current.KeyAllContrastUp, v => SettingsManager.Current.KeyAllContrastUp = v);
                AddKeyBinder("Contrast ALL -", SettingsManager.Current.KeyAllContrastDown, v => SettingsManager.Current.KeyAllContrastDown = v);
            }

            var btnSave = new Button
            {
                Text = "Save && Apply",
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0, 120, 212),
                ForeColor = Color.White,
                Size = new Size(348, 28),
                Location = new Point(16, y + 8),
                Cursor = Cursors.Hand
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += (s, e) =>
            {
                SettingsManager.SetStartWithWindows(_chkStartup.Checked);
                SettingsManager.Current.StepSize = (int)_numStep.Value;
                SettingsManager.Current.ScheduleEnabled = _chkSchedule.Checked;
                SettingsManager.Current.DayTime = _txtDayTime.Text.Trim();
                SettingsManager.Current.DayBrightness = (int)_numDayBright.Value;
                SettingsManager.Current.NightTime = _txtNightTime.Text.Trim();
                SettingsManager.Current.NightBrightness = (int)_numNightBright.Value;
                if (_cbTargetMonitor != null && _cbTargetMonitor.SelectedIndex >= 0)
                {
                    SettingsManager.Current.HotkeyTargetMonitorIndex = _cbTargetMonitor.SelectedIndex;
                }

                foreach (var item in _binders.Values)
                {
                    string keyText = item.Box.Text;
                    if (keyText == "Press Keys..." || keyText.EndsWith("..."))
                    {
                        keyText = item.DefaultVal;
                        item.Box.Text = keyText;
                    }
                    item.Setter(keyText);
                }

                SettingsManager.Save();
                _onSavedCallback?.Invoke();
                this.Hide();
            };
            _scrollPanel.Controls.Add(btnSave);

            var ver = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            var lblVer = new Label
            {
                Text = ver == null ? "PhotonTray • by Stanorius" : $"PhotonTray v{ver.Major}.{ver.Minor}.{ver.Build} • by Stanorius",
                ForeColor = Color.FromArgb(140, 140, 150),
                Font = new Font("Segoe UI Variable Text", 8f),
                Location = new Point(16, y + 40),
                AutoSize = true
            };
            _scrollPanel.Controls.Add(lblVer);

            this.ClientSize = new Size(385, Math.Min(y + 72, 560));
        }

        private void PositionAboveTaskbar()
        {
            var screen = Screen.FromPoint(Cursor.Position);
            var area = screen.WorkingArea;
            int x = area.Right - this.Width - 12;
            int y = area.Bottom - this.Height - 12;
            this.Location = new Point(x, y);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            this.Hide();
        }
    }
}