
using System;
using System.Runtime.InteropServices;

namespace GameLingo.Services
{
    public class MouseTracker
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetCursorPos(out POINT point);

        public POINT GetPosition()
        {
            if (!GetCursorPos(out POINT point))
            {
                throw new InvalidOperationException(
                    "Unable to get cursor position.");
            }

            return point;
        }
    }
}
