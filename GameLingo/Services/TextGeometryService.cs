
using System;
using OpenCvSharp;

namespace GameLingo.Services
{
    public static class TextGeometryService
    {
        private const double OrientationThreshold = 1.5;
        private const double SafetyMarginFactor = 2.0;
        private const double ExpansionFactor = 12.0;

        public enum TextOrientation
        {
            Unknown,
            Horizontal,
            Vertical
        }

        public readonly record struct GeometryResult(
            TextOrientation Orientation,
            double CharacterSize,
            int SafetyMargin,
            int ExpansionSize,
            bool ExpandLeft,
            bool ExpandRight,
            bool ExpandTop,
            bool ExpandBottom
        )
        {
            public bool NeedsExpansion =>
                ExpandLeft ||
                ExpandRight ||
                ExpandTop ||
                ExpandBottom;
        }

        public static GeometryResult Analyze(
            Rect region,
            int captureWidth,
            int captureHeight)
        {
            var orientation = GetOrientation(region);

            double characterSize = EstimateCharacterSize(region);

            int safetyMargin = (int)Math.Ceiling(
                characterSize * SafetyMarginFactor
            );

            int expansionSize = (int)Math.Ceiling(
                characterSize * ExpansionFactor
            );

            bool expandLeft = false;
            bool expandRight = false;
            bool expandTop = false;
            bool expandBottom = false;

            if (orientation == TextOrientation.Horizontal)
            {
                expandLeft = region.X <= safetyMargin;

                expandRight =
                    captureWidth - region.Right <= safetyMargin;
            }
            else if (orientation == TextOrientation.Vertical)
            {
                expandTop = region.Y <= safetyMargin;

                expandBottom =
                    captureHeight - region.Bottom <= safetyMargin;
            }

            return new GeometryResult(
                orientation,
                characterSize,
                safetyMargin,
                expansionSize,
                expandLeft,
                expandRight,
                expandTop,
                expandBottom
            );
        }

        private static TextOrientation GetOrientation(Rect region)
        {
            if (region.Width <= 0 || region.Height <= 0)
                return TextOrientation.Unknown;

            double ratio =
                (double)region.Height / region.Width;

            if (ratio >= OrientationThreshold)
                return TextOrientation.Vertical;

            if (ratio <= 1.0 / OrientationThreshold)
                return TextOrientation.Horizontal;

            return TextOrientation.Unknown;
        }

        private static double EstimateCharacterSize(Rect region)
        {
            double size = Math.Min(
                region.Width,
                region.Height
            );

            // Approximate removal of existing crop padding.
            size *= 0.60;

            return Math.Clamp(size, 8.0, 128.0);
        }
    }
}
