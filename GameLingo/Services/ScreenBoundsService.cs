
using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace GameLingo.Services
{
    public static class ScreenBoundsService
    {
        private const uint MonitorDefaultToNearest = 2;

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo
        {
            public int Size;
            public NativeRect Monitor;
            public NativeRect WorkArea;
            public uint Flags;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(
            NativePoint point,
            uint flags
        );

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorInfo(
            IntPtr monitor,
            ref MonitorInfo info
        );

        public static Rectangle GetBounds(int x, int y)
        {
            var point = new NativePoint
            {
                X = x,
                Y = y
            };

            IntPtr monitor = MonitorFromPoint(
                point,
                MonitorDefaultToNearest
            );

            var info = new MonitorInfo
            {
                Size = Marshal.SizeOf<MonitorInfo>()
            };

            if (!GetMonitorInfo(monitor, ref info))
            {
                throw new InvalidOperationException(
                    "Unable to get monitor bounds."
                );
            }

            return Rectangle.FromLTRB(
                info.Monitor.Left,
                info.Monitor.Top,
                info.Monitor.Right,
                info.Monitor.Bottom
            );
        }
    }
}
