using System;
using System.Drawing;
using System.Drawing.Imaging;
using OpenCvSharp;

namespace GameLingo.Services
{
    public static class TextCropService
    {
        public static Bitmap Crop(
            Bitmap source,
            Rect region)
        {
            var bounds = new Rectangle(
                0,
                0,
                source.Width,
                source.Height
            );

            var cropArea = new Rectangle(
                region.X,
                region.Y,
                region.Width,
                region.Height
            );

            cropArea = Rectangle.Intersect(
                bounds,
                cropArea
            );

            if (cropArea.Width <= 0 ||
                cropArea.Height <= 0)
            {
                throw new ArgumentException(
                    "Invalid text region."
                );
            }

            return source.Clone(
                cropArea,
                PixelFormat.Format24bppRgb
            );
        }
    }
}