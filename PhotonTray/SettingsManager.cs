using System;
using System.IO;
using System.Text.Json;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PhotonTray
{
    public class AppSettings
    {
        public int StepSize { get; set; } = 10;
        public int HotkeyTargetMonitorIndex { get; set; } = 0;
        public bool ScheduleEnabled { get; set; } = false;
        public string DayTime { get; set; } = "07:00";
        public int DayBrightness { get; set; } = 80;
        public string NightTime { get; set; } = "20:00";
        public int NightBrightness { get; set; } = 35;
        public string KeyBrightUp { get; set; } = "None";
        public string KeyBrightDown { get; set; } = "None";
        public string KeyContrastUp { get; set; } = "None";
        public string KeyContrastDown { get; set; } = "None";
        public string KeySharpUp { get; set; } = "None";
        public string KeySharpDown { get; set; } = "None";
        public string KeyAllBrightUp { get; set; } = "None";
        public string KeyAllBrightDown { get; set; } = "None";
        public string KeyAllContrastUp { get; set; } = "None";
        public string KeyAllContrastDown { get; set; } = "None";
    }

    public static class SettingsManager
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppName = "PhotonTray";

        private static readonly string SettingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PhotonTray", "settings.json");

        public static AppSettings Current { get; private set; } = new();

        static SettingsManager()
        {
            Load();
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    string json = File.ReadAllText(SettingsPath);
                    Current = JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
                }
            }
            catch
            {
                Current = new AppSettings();
            }
        }

        public static void Save()
        {
            try
            {
                string dir = Path.GetDirectoryName(SettingsPath)!;
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string json = JsonSerializer.Serialize(Current, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(SettingsPath, json);
            }
            catch { }
        }

        public static bool IsStartWithWindows()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKey, false);
                return key?.GetValue(AppName) != null;
            }
            catch
            {
                return false;
            }
        }

        public static void SetStartWithWindows(bool enable)
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKey, true);
                if (key == null) return;

                if (enable)
                {
                    string exePath = Environment.ProcessPath ?? Application.ExecutablePath;
                    key.SetValue(AppName, $"\"{exePath}\"");
                }
                else
                {
                    key.DeleteValue(AppName, false);
                }
            }
            catch { }
        }
    }
}
