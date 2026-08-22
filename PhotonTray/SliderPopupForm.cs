using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PhotonTray
{
    public class SliderPopupForm : Form
    {
        private List<MonitorInfo> _monitors = new();
        private MonitorInfo? _selectedMonitor;
        private bool _applyToAll = false;

        private Panel _containerPanel = null!;
        private Label _lblSingleMonitorTitle = null!;
        private ComboBox _cbMonitors = null!;
        private CheckBox _chkApplyToAll = null!;
        private Label _lblBrightness = null!;
        private FluentSlider _tbBrightness = null!;
        private Label _lblContrast = null!;
        private FluentSlider _tbContrast = null!;
        private Button _btnHide = null!;

        private CancellationTokenSource? _brightCts;
        private CancellationTokenSource? _contrastCts;
        private bool _isUpdatingUi = false;

        public SliderPopupForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;
            this.ShowInTaskbar = false;
            this.TopMost = true;

            ThemeHelper.ApplyWindows11Theme(this);
            InitializeLayout();
        }

        private void InitializeLayout()
        {
            _containerPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16),
                BackColor = Color.Transparent
            };
            this.Controls.Add(_containerPanel);

            int currentY = 14;

            // Single Monitor Title
            _lblSingleMonitorTitle = new Label
            {
                Font = new Font("Segoe UI Variable Display", 10.5f, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(16, currentY),
                AutoSize = true,
                Visible = true
            };
            _containerPanel.Controls.Add(_lblSingleMonitorTitle);

            // Multi-Monitor Dropdown
            _cbMonitors = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(38, 38, 42),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Variable Text", 9f),
                Location = new Point(16, currentY - 2),
                Size = new Size(160, 24),
                Visible = false
            };
            _cbMonitors.SelectedIndexChanged += CbMonitors_SelectedIndexChanged;
            _containerPanel.Controls.Add(_cbMonitors);

            // Multi-Monitor Checkbox
            _chkApplyToAll = new CheckBox
            {
                Text = "Sync all",
                AutoSize = true,
                ForeColor = Color.FromArgb(200, 200, 200),
                Font = new Font("Segoe UI Variable Text", 8.5f),
                Location = new Point(186, currentY + 1),
                Visible = false,
                Cursor = Cursors.Hand
            };
            _chkApplyToAll.CheckedChanged += (s, e) => _applyToAll = _chkApplyToAll.Checked;
            _containerPanel.Controls.Add(_chkApplyToAll);
            currentY += 34;

            // Brightness
            _lblBrightness = new Label
            {
                Text = "Brightness: --%",
                ForeColor = Color.FromArgb(220, 220, 220),
                Location = new Point(16, currentY),
                AutoSize = true
            };
            _containerPanel.Controls.Add(_lblBrightness);

            _tbBrightness = new FluentSlider
            {
                Minimum = 0,
                Maximum = 100,
                Size = new Size(260, 20),
                Location = new Point(16, currentY + 20)
            };
            _tbBrightness.Scroll += (s, e) => OnBrightnessChanged(_tbBrightness.Value);
            _tbBrightness.ValueChanged += (s, e) => OnBrightnessChanged(_tbBrightness.Value);
            _containerPanel.Controls.Add(_tbBrightness);
            currentY += 46;

            // Contrast
            _lblContrast = new Label
            {
                Text = "Contrast: --%",
                ForeColor = Color.FromArgb(220, 220, 220),
                Location = new Point(16, currentY),
                AutoSize = true
            };
            _containerPanel.Controls.Add(_lblContrast);

            _tbContrast = new FluentSlider
            {
                Minimum = 0,
                Maximum = 100,
                Size = new Size(260, 20),
                Location = new Point(16, currentY + 20)
            };
            _tbContrast.Scroll += (s, e) => OnContrastChanged(_tbContrast.Value);
            _tbContrast.ValueChanged += (s, e) => OnContrastChanged(_tbContrast.Value);
            _containerPanel.Controls.Add(_tbContrast);
            currentY += 48;

            // Hide Button
            _btnHide = new Button
            {
                Text = "Hide PhotonTray",
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(42, 42, 46),
                ForeColor = Color.Gainsboro,
                Size = new Size(260, 28),
                Location = new Point(16, currentY),
                Cursor = Cursors.Hand
            };
            _btnHide.FlatAppearance.BorderSize = 0;
            _btnHide.Click += (s, e) => this.Hide();
            _containerPanel.Controls.Add(_btnHide);

            this.ClientSize = new Size(292, currentY + 44);
        }

        public void ShowAtTaskbar()
        {
            RefreshMonitorsList();
            PositionAboveTaskbar();
            this.Show();
            this.Activate();
        }

        private void RefreshMonitorsList()
        {
            _monitors = MonitorManager.GetPhysicalMonitors();

            if (_monitors.Count == 0)
            {
                _lblSingleMonitorTitle.Text = "No DDC/CI Monitors Found";
                _lblSingleMonitorTitle.Visible = true;
                _cbMonitors.Visible = false;
                _chkApplyToAll.Visible = false;
                _tbBrightness.Enabled = false;
                _tbContrast.Enabled = false;
                return;
            }

            _tbBrightness.Enabled = true;
            _tbContrast.Enabled = true;

            if (_monitors.Count == 1)
            {
                _selectedMonitor = _monitors[0];
                _lblSingleMonitorTitle.Text = string.IsNullOrWhiteSpace(_selectedMonitor.Description)
                    ? "Display 1"
                    : _selectedMonitor.Description;

                _lblSingleMonitorTitle.Visible = true;
                _cbMonitors.Visible = false;
                _chkApplyToAll.Visible = false;
            }
            else
            {
                _lblSingleMonitorTitle.Visible = false;
                _cbMonitors.Visible = true;
                _chkApplyToAll.Visible = true;

                _isUpdatingUi = true;
                _cbMonitors.Items.Clear();
                foreach (var mon in _monitors)
                {
                    _cbMonitors.Items.Add(string.IsNullOrWhiteSpace(mon.Description) ? "Generic Monitor" : mon.Description);
                }

                int prevIndex = _monitors.IndexOf(_selectedMonitor!);
                _cbMonitors.SelectedIndex = prevIndex >= 0 ? prevIndex : 0;
                _selectedMonitor = _monitors[_cbMonitors.SelectedIndex];
                _isUpdatingUi = false;
            }

            UpdateSlidersForActiveMonitor();
        }

        private void CbMonitors_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (_cbMonitors.SelectedIndex >= 0 && _cbMonitors.SelectedIndex < _monitors.Count)
            {
                _selectedMonitor = _monitors[_cbMonitors.SelectedIndex];
                UpdateSlidersForActiveMonitor();
            }
        }

        private void UpdateSlidersForActiveMonitor()
        {
            if (_selectedMonitor == null) return;

            _isUpdatingUi = true;
            _tbBrightness.Value = (int)_selectedMonitor.Brightness.Current;
            _lblBrightness.Text = $"Brightness: {_tbBrightness.Value}%";

            _tbContrast.Value = (int)_selectedMonitor.Contrast.Current;
            _lblContrast.Text = $"Contrast: {_tbContrast.Value}%";
            _isUpdatingUi = false;
        }

        private void OnBrightnessChanged(int val)
        {
            if (_isUpdatingUi) return;
            _lblBrightness.Text = $"Brightness: {val}%";

            _brightCts?.Cancel();
            _brightCts = new CancellationTokenSource();
            var token = _brightCts.Token;

            Task.Delay(30, token).ContinueWith(t =>
            {
                if (!t.IsCanceled)
                {
                    if (_applyToAll)
                    {
                        foreach (var mon in _monitors)
                        {
                            mon.Brightness.Current = (uint)val;
                            MonitorManager.SetSetting(mon.PhysicalHandle, SettingType.Brightness, (uint)val);
                        }
                    }
                    else if (_selectedMonitor != null)
                    {
                        _selectedMonitor.Brightness.Current = (uint)val;
                        MonitorManager.SetSetting(_selectedMonitor.PhysicalHandle, SettingType.Brightness, (uint)val);
                    }
                }
            }, TaskScheduler.Default);
        }

        private void OnContrastChanged(int val)
        {
            if (_isUpdatingUi) return;
            _lblContrast.Text = $"Contrast: {val}%";

            _contrastCts?.Cancel();
            _contrastCts = new CancellationTokenSource();
            var token = _contrastCts.Token;

            Task.Delay(30, token).ContinueWith(t =>
            {
                if (!t.IsCanceled)
                {
                    if (_applyToAll)
                    {
                        foreach (var mon in _monitors)
                        {
                            mon.Contrast.Current = (uint)val;
                            MonitorManager.SetSetting(mon.PhysicalHandle, SettingType.Contrast, (uint)val);
                        }
                    }
                    else if (_selectedMonitor != null)
                    {
                        _selectedMonitor.Contrast.Current = (uint)val;
                        MonitorManager.SetSetting(_selectedMonitor.PhysicalHandle, SettingType.Contrast, (uint)val);
                    }
                }
            }, TaskScheduler.Default);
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