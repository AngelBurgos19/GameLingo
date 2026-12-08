
using System;
using System.Drawing;
using OpenCvSharp;

namespace GameLingo.Services
{
    public static class AdaptiveCaptureService
    {
        public const int MaxAttempts = 2;

        private const int MaxLength = 1600;
        private const int MinThickness = 96;

        public static Rectangle? CalculateNextCapture(
            Rectangle currentCapture,
            Rect selectedRegion,
            Rectangle screenBounds)
        {
            var geometry = TextGeometryService.Analyze(
                selectedRegion,
                currentCapture.Width,
                currentCapture.Height
            );

            if (!geometry.NeedsExpansion)
                return null;

            int left = currentCapture.X + selectedRegion.X;
            int top = currentCapture.Y + selectedRegion.Y;

            int right = left + selectedRegion.Width;
            int bottom = top + selectedRegion.Height;

            int margin = geometry.SafetyMargin;
            int expansion = geometry.ExpansionSize;

            left -= margin;
            right += margin;
            top -= margin;
            bottom += margin;

            if (geometry.ExpandLeft)
                left = Math.Min(
                    left,
                    currentCapture.Left - expansion
                );

            if (geometry.ExpandRight)
                right = Math.Max(
                    right,
                    currentCapture.Right + expansion
                );

            if (geometry.ExpandTop)
                top = Math.Min(
                    top,
                    currentCapture.Top - expansion
                );

            if (geometry.ExpandBottom)
                bottom = Math.Max(
                    bottom,
                    currentCapture.Bottom + expansion
                );

            int width = right - left;
            int height = bottom - top;

            if (width < MinThickness)
            {
                left -= (MinThickness - width) / 2;
                width = MinThickness;
            }

            if (height < MinThickness)
            {
                top -= (MinThickness - height) / 2;
                height = MinThickness;
            }

            // Do not truncate the selected text to fit the limit.
            if (width > MaxLength || height > MaxLength)
                return null;

            var nextCapture = new Rectangle(
                left,
                top,
                width,
                height
            );

            nextCapture = Rectangle.Intersect(
                nextCapture,
                screenBounds
            );

            if (nextCapture.Width <= 0 ||
                nextCapture.Height <= 0)
            {
                return null;
            }

            if (nextCapture == currentCapture)
                return null;

            return nextCapture;
        }
    }
}
