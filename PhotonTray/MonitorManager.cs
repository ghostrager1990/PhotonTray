using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace PhotonTray
{
    public enum SettingType { Brightness, Contrast }

    public class MonitorCapabilities
    {
        public bool IsSupported { get; set; }
        public uint Min { get; set; }
        public uint Current { get; set; }
        public uint Max { get; set; }
    }

    public class MonitorInfo
    {
        public IntPtr PhysicalHandle { get; set; }
        public string Description { get; set; } = string.Empty;
        public MonitorCapabilities Brightness { get; set; } = new();
        public MonitorCapabilities Contrast { get; set; } = new();
    }

    public static class MonitorManager
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct PHYSICAL_MONITOR
        {
            public IntPtr hPhysicalMonitor;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szPhysicalMonitorDescription;
        }

        private delegate bool EnumMonitorsDelegate(IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")]
        private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, EnumMonitorsDelegate lpfnEnum, IntPtr dwData);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, out uint pdwNumberOfPhysicalMonitors);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, uint dwPhysicalMonitorArraySize, [Out] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool GetMonitorBrightness(IntPtr hMonitor, out uint pdwMinimumBrightness, out uint pdwCurrentBrightness, out uint pdwMaximumBrightness);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool SetMonitorBrightness(IntPtr hMonitor, uint dwNewBrightness);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool GetMonitorContrast(IntPtr hMonitor, out uint pdwMinimumContrast, out uint pdwCurrentContrast, out uint pdwMaximumContrast);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool SetMonitorContrast(IntPtr hMonitor, uint dwNewContrast);

        // Cached list to eliminate repeated I2C queries on click
        private static List<MonitorInfo>? _cachedMonitors;

        public static List<MonitorInfo> GetPhysicalMonitors(bool forceRefresh = false)
        {
            if (_cachedMonitors != null && !forceRefresh)
            {
                // Rapidly read current values without slow string handshakes
                foreach (var mon in _cachedMonitors)
                {
                    if (GetMonitorBrightness(mon.PhysicalHandle, out _, out uint curB, out _))
                        mon.Brightness.Current = curB;

                    if (GetMonitorContrast(mon.PhysicalHandle, out _, out uint curC, out _))
                        mon.Contrast.Current = curC;
                }
                return _cachedMonitors;
            }

            var monitors = new List<MonitorInfo>();

            EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr hMon, IntPtr hdc, ref RECT rect, IntPtr data) =>
            {
                if (GetNumberOfPhysicalMonitorsFromHMONITOR(hMon, out uint count) && count > 0)
                {
                    var physMonitors = new PHYSICAL_MONITOR[count];
                    if (GetPhysicalMonitorsFromHMONITOR(hMon, count, physMonitors))
                    {
                        foreach (var phys in physMonitors)
                        {
                            var info = new MonitorInfo
                            {
                                PhysicalHandle = phys.hPhysicalMonitor,
                                Description = phys.szPhysicalMonitorDescription
                            };

                            if (GetMonitorBrightness(phys.hPhysicalMonitor, out uint minB, out uint curB, out uint maxB))
                            {
                                info.Brightness = new MonitorCapabilities { IsSupported = true, Min = minB, Current = curB, Max = maxB };
                            }

                            if (GetMonitorContrast(phys.hPhysicalMonitor, out uint minC, out uint curC, out uint maxC))
                            {
                                info.Contrast = new MonitorCapabilities { IsSupported = true, Min = minC, Current = curC, Max = maxC };
                            }

                            monitors.Add(info);
                        }
                    }
                }
                return true;
            }, IntPtr.Zero);

            _cachedMonitors = monitors;
            return monitors;
        }

        public static bool SetSetting(IntPtr physicalHandle, SettingType setting, uint value)
        {
            return setting switch
            {
                SettingType.Brightness => SetMonitorBrightness(physicalHandle, Math.Clamp(value, 0, 100)),
                SettingType.Contrast => SetMonitorContrast(physicalHandle, Math.Clamp(value, 0, 100)),
                _ => false
            };
        }
    }
}