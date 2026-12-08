
using System;
using System.Drawing;

namespace GameLingo.Services
{
    public class ScreenCaptureService
    {
        public Bitmap CaptureAroundCursor(
            int cursorX,
            int cursorY,
            int width = 480,
            int height = 480)
        {
            var bounds = new Rectangle(
                cursorX - width / 2,
                cursorY - height / 2,
                width,
                height
            );

            return CaptureRegion(bounds);
        }

        public Bitmap CaptureRegion(Rectangle bounds)
        {
            if (bounds.Width <= 0 ||
                bounds.Height <= 0)
            {
                throw new ArgumentException(
                    "Capture dimensions must be positive."
                );
            }

            var bitmap = new Bitmap(
                bounds.Width,
                bounds.Height
            );

            try
            {
                using var graphics =
                    Graphics.FromImage(bitmap);

                graphics.CopyFromScreen(
                    bounds.X,
                    bounds.Y,
                    0,
                    0,
                    bounds.Size,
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
