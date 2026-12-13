using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TayanTime
{
    // Movie Mode: a reminder is skipped (not deferred) while VLC is fullscreen on
    // the primary monitor. VLC on another monitor, windowed VLC, and browsers
    // do not count.
    static class MovieMode
    {
        private const string PlayerProcess = "vlc";
        private const int GWL_STYLE = -16;
        private const int WS_CAPTION = 0x00C00000;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int index);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

        public static bool VlcFullscreenOnPrimary()
        {
            // Cheap early exit: no VLC running.
            HashSet<uint> vlcIds = new HashSet<uint>();
            foreach (Process p in Process.GetProcessesByName(PlayerProcess))
            {
                vlcIds.Add((uint)p.Id);
                p.Dispose();
            }
            if (vlcIds.Count == 0)
            {
                return false;
            }

            Rectangle primary = Screen.PrimaryScreen.Bounds;
            bool found = false;
            EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                uint pid;
                GetWindowThreadProcessId(hWnd, out pid);
                // A window with a title bar is windowed VLC, even when maximized
                // to cover the screen; the fullscreen video window has none.
                bool hasTitleBar = (GetWindowLong(hWnd, GWL_STYLE) & WS_CAPTION) == WS_CAPTION;
                if (vlcIds.Contains(pid) && IsWindowVisible(hWnd) && !IsIconic(hWnd) && !hasTitleBar)
                {
                    RECT r;
                    GetWindowRect(hWnd, out r);
                    // Fullscreen = the window covers the whole primary monitor.
                    if (r.Left <= primary.Left && r.Top <= primary.Top &&
                        r.Right >= primary.Right && r.Bottom >= primary.Bottom)
                    {
                        found = true;
                        return false;   // stop enumerating
                    }
                }
                return true;
            }, IntPtr.Zero);
            return found;
        }
    }
}
