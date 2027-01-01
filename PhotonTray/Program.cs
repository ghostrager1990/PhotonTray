using System;
using System.Threading;
using System.Windows.Forms;

namespace PhotonTray
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            const string mutexName = "Local\\PhotonTray_SingleInstance_Mutex";
            using var appMutex = new Mutex(true, mutexName, out bool isNewInstance);

            if (!isNewInstance)
            {
                // Another instance is already running in tray
                return;
            }

            try
            {
                ApplicationConfiguration.Initialize();
                Application.Run(new TrayApplicationContext());
            }
            finally
            {
                MonitorManager.DisposeCachedMonitors();
                HotkeyManager.Dispose();
                try { appMutex.ReleaseMutex(); } catch (ApplicationException) { }
            }
        }
    }
}
