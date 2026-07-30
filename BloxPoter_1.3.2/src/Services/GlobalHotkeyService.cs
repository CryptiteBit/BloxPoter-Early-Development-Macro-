using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace BloxPoter.Services
{
    public class GlobalHotkeyService
    {
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const int WM_HOTKEY = 0x0312;

        private HwndSource? _source;
        private IntPtr _handle;
        private int _startId = 1;
        private int _stopId = 2;

        public event Action? StartRequested;
        public event Action? StopRequested;

        public void Attach(Window window)
        {
            var helper = new WindowInteropHelper(window);
            _handle = helper.EnsureHandle();
            _source = HwndSource.FromHwnd(_handle);
            _source?.AddHook(WndProc);
        }

        public void Register(uint startVk, uint stopVk)
        {
            UnregisterHotKey(_handle, _startId);
            UnregisterHotKey(_handle, _stopId);
            RegisterHotKey(_handle, _startId, 0, startVk);
            RegisterHotKey(_handle, _stopId, 0, stopVk);
        }

        public void Detach()
        {
            UnregisterHotKey(_handle, _startId);
            UnregisterHotKey(_handle, _stopId);
            _source?.RemoveHook(WndProc);
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                if (id == _startId) StartRequested?.Invoke();
                else if (id == _stopId) StopRequested?.Invoke();
                handled = true;
            }
            return IntPtr.Zero;
        }
    }
}
