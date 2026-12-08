
using System;
using System.Drawing;

namespace GameLingo.Services
{
    public class ScreenCaptureService
    {
        public Bitmap CaptureAroundCursor(
            int cursorX,
            int cursorY,
            int width = 640,
            int height = 360)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentException(
                    "Capture dimensions must be positive.");
            }

            int x = cursorX - width / 2;
            int y = cursorY - height / 2;

            Bitmap bitmap = new Bitmap(width, height);

            try
            {
                using Graphics graphics =
                    Graphics.FromImage(bitmap);

                graphics.CopyFromScreen(
                    x,
                    y,
                    0,
                    0,
                    new Size(width, height),
                    CopyPixelOperation.SourceCopy
                );

                return bitmap;
            }
            catch
            {
                bitmap.Dispose();
                throw;
            }
        }
    }
}
