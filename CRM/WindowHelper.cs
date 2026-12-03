using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using System;
using System.Runtime.InteropServices;
using WinRT.Interop;

namespace CRM
{
    public static class WindowHelper
    {
        public static IntPtr GetHandle(Window window) => WindowNative.GetWindowHandle(window);

        /// <summary>Resizes to the given size in device independent pixels.</summary>
        public static void Resize(Window window, int width, int height)
        {
            IntPtr hwnd = GetHandle(window);
            double scale = GetDpiForWindow(hwnd) / 96.0;
            window.AppWindow.Resize(new global::Windows.Graphics.SizeInt32((int)(width * scale), (int)(height * scale)));
        }

        /// <summary>Sets the title bar and taskbar icon to Resources\Icon.ico from the output folder.</summary>
        public static void SetIcon(Window window)
        {
            window.AppWindow.SetIcon(System.IO.Path.Combine(AppContext.BaseDirectory, "Resources", "Icon.ico"));
        }

        /// <summary>Keeps <see cref="App.ActiveWindow"/> current for dialogs.</summary>
        public static void TrackActive(Window window)
        {
            window.Activated += (s, e) =>
            {
                if (e.WindowActivationState != WindowActivationState.Deactivated)
                {
                    App.ActiveWindow = window;
                }
            };
            window.Closed += (s, e) =>
            {
                if (App.ActiveWindow == window)
                {
                    App.ActiveWindow = App.MainWindow;
                }
            };
        }

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);
    }
}
