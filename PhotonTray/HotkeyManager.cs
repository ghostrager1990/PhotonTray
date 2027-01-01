using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PhotonTray
{
    public static class HotkeyManager
    {
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private class HotkeyWindow : NativeWindow, IDisposable
        {
            private const int WM_HOTKEY = 0x0312;

            public HotkeyWindow()
            {
                CreateHandle(new CreateParams());
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WM_HOTKEY)
                {
                    int id = m.WParam.ToInt32();
                    if (_actions.TryGetValue(id, out var action))
                    {
                        action?.Invoke();
                    }
                }
                base.WndProc(ref m);
            }

            public void Dispose()
            {
                if (Handle != IntPtr.Zero)
                {
                    DestroyHandle();
                }
            }
        }

        private static readonly HotkeyWindow _window = new();
        private static readonly Dictionary<int, Action> _actions = new();
        private static int _currentId = 9000;

        public static void ClearHotkeys()
        {
            foreach (var id in _actions.Keys)
            {
                UnregisterHotKey(_window.Handle, id);
            }
            _actions.Clear();
        }

        public static bool Register(Keys key, Action action)
        {
            if (key == Keys.None) return false;

            uint modifiers = 0;
            if ((key & Keys.Control) == Keys.Control) modifiers |= 0x0002;
            if ((key & Keys.Alt) == Keys.Alt) modifiers |= 0x0001;
            if ((key & Keys.Shift) == Keys.Shift) modifiers |= 0x0004;

            Keys pureKey = key & ~Keys.Control & ~Keys.Alt & ~Keys.Shift;
            if (pureKey == Keys.None) return false;

            int id = ++_currentId;
            if (RegisterHotKey(_window.Handle, id, modifiers, (uint)pureKey))
            {
                _actions[id] = action;
                return true;
            }
            return false;
        }

        public static void Dispose()
        {
            ClearHotkeys();
            _window.Dispose();
        }
    }
}
