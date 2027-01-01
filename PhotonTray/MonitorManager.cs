using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace PhotonTray
{
    public enum SettingType { Brightness, Contrast }

    public class MonitorCapabilities
    {
        public bool IsSupported { get; set; }
        public uint Min { get; set; }
        public uint Current { get; set; }
        public uint Max { get; set; } = 100;
    }

    public class MonitorInfo
    {
        public IntPtr HMonitor { get; set; }
        public IntPtr PhysicalHandle { get; set; }
        public string Description { get; set; } = string.Empty;
        public bool IsHdrActive { get; set; }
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
        private static extern bool DestroyPhysicalMonitors(uint dwPhysicalMonitorArraySize, [In] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool GetMonitorBrightness(IntPtr hMonitor, out uint pdwMinimumBrightness, out uint pdwCurrentBrightness, out uint pdwMaximumBrightness);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool SetMonitorBrightness(IntPtr hMonitor, uint dwNewBrightness);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool GetMonitorContrast(IntPtr hMonitor, out uint pdwMinimumContrast, out uint pdwCurrentContrast, out uint pdwMaximumContrast);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool SetMonitorContrast(IntPtr hMonitor, uint dwNewContrast);

        private static readonly object CacheLock = new();
        private static List<MonitorInfo>? _cachedMonitors;

        public static List<MonitorInfo> GetPhysicalMonitors(bool forceRefresh = false)
        {
            lock (CacheLock)
            {
                if (_cachedMonitors != null && !forceRefresh)
                {
                    foreach (var mon in _cachedMonitors)
                    {
                        var (isHdr, sdrPct) = HdrBrightnessHelper.GetHdrState(mon.HMonitor);
                        mon.IsHdrActive = isHdr;

                        if (isHdr)
                        {
                            mon.Brightness.IsSupported = true;
                            mon.Brightness.Min = 0;
                            mon.Brightness.Max = 100;
                            mon.Brightness.Current = sdrPct;
                        }
                        else if (mon.Brightness.IsSupported &&
                                 GetMonitorBrightness(mon.PhysicalHandle, out _, out uint curB, out _))
                        {
                            mon.Brightness.Current = curB;
                        }

                        if (mon.Contrast.IsSupported &&
                            GetMonitorContrast(mon.PhysicalHandle, out _, out uint curC, out _))
                        {
                            mon.Contrast.Current = curC;
                        }
                    }
                    return _cachedMonitors;
                }

                // Release previously cached physical monitor handles before re-enumerating
                ReleaseHandlesUnsafe(_cachedMonitors);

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
                                    HMonitor = hMon,
                                    PhysicalHandle = phys.hPhysicalMonitor,
                                    Description = phys.szPhysicalMonitorDescription
                                };

                                var (isHdr, sdrPct) = HdrBrightnessHelper.GetHdrState(hMon);
                                info.IsHdrActive = isHdr;

                                if (isHdr)
                                {
                                    info.Brightness = new MonitorCapabilities { IsSupported = true, Min = 0, Current = sdrPct, Max = 100 };
                                }
                                else if (GetMonitorBrightness(phys.hPhysicalMonitor, out uint minB, out uint curB, out uint maxB) && maxB > minB)
                                {
                                    info.Brightness = new MonitorCapabilities { IsSupported = true, Min = minB, Current = curB, Max = maxB };
                                }

                                if (GetMonitorContrast(phys.hPhysicalMonitor, out uint minC, out uint curC, out uint maxC) && maxC > minC)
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
        }

        public static void DisposeCachedMonitors()
        {
            lock (CacheLock)
            {
                ReleaseHandlesUnsafe(_cachedMonitors);
                _cachedMonitors = null;
            }
        }

        private static void ReleaseHandlesUnsafe(List<MonitorInfo>? monitors)
        {
            if (monitors == null || monitors.Count == 0) return;

            try
            {
                var array = new PHYSICAL_MONITOR[monitors.Count];
                for (int i = 0; i < monitors.Count; i++)
                {
                    array[i] = new PHYSICAL_MONITOR
                    {
                        hPhysicalMonitor = monitors[i].PhysicalHandle,
                        szPhysicalMonitorDescription = monitors[i].Description
                    };
                }
                DestroyPhysicalMonitors((uint)array.Length, array);
            }
            catch { }
        }

        public static bool SetSetting(MonitorInfo mon, SettingType setting, uint value)
        {
            if (setting == SettingType.Brightness && mon.IsHdrActive)
            {
                return HdrBrightnessHelper.SetSdrBrightnessPercent(mon.HMonitor, value);
            }

            var caps = setting == SettingType.Brightness ? mon.Brightness : mon.Contrast;
            return SetSetting(mon.PhysicalHandle, setting, value, caps.Min, caps.Max);
        }

        public static bool SetSetting(IntPtr physicalHandle, SettingType setting, uint value, uint min = 0, uint max = 100)
        {
            uint clamped = Math.Clamp(value, min, max);
            return setting switch
            {
                SettingType.Brightness => SetMonitorBrightness(physicalHandle, clamped),
                SettingType.Contrast => SetMonitorContrast(physicalHandle, clamped),
                _ => false
            };
        }
    }
}
