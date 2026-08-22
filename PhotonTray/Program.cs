using System;
using System.Threading;
using System.Windows.Forms;

namespace PhotonTray
{
    internal static class Program
    {
        private static Mutex? _appMutex;

        [STAThread]
        static void Main()
        {
            const string mutexName = "Local\\PhotonTray_SingleInstance_Mutex";
            _appMutex = new Mutex(true, mutexName, out bool isNewInstance);

            if (!isNewInstance)
            {
                // Another instance is already running in tray
                return;
            }

            ApplicationConfiguration.Initialize();
            Application.Run(new TrayApplicationContext());

            _appMutex?.ReleaseMutex();
        }
    }
}