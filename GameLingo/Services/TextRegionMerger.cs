

using System;
using System.Collections.Generic;
using OpenCvSharp;

namespace GameLingo.Services
{
    public static class TextRegionMerger
    {
        private const double MinHorizontalOverlap = 0.35;
        private const double MinWidthSimilarity = 0.30;
        private const double MaxVerticalGap = 1.80;
        private const double MaxCenterOffset = 0.55;

        public static List<Rect> MergeVertical(
            IEnumerable<Rect> regions)
        {
            var merged = new List<Rect>(regions);

            merged.Sort((a, b) => a.Y.CompareTo(b.Y));

            bool changed;

            do
            {
                changed = false;

                for (int i = 0; i < merged.Count; i++)
                {
                    for (int j = i + 1;
                         j < merged.Count;
                         j++)
                    {
                        if (!CanMergeVertical(
                            merged[i],
                            merged[j]))
                        {
                            continue;
                        }

                        merged[i] = Union(
                            merged[i],
                            merged[j]
                        );

                        merged.RemoveAt(j);

                        changed = true;

                        break;
                    }

                    if (changed)
                        break;
                }
            }
            while (changed);

            return merged;
        }

        private static bool CanMergeVertical(
            Rect a,
            Rect b)
        {
            // Ignore wide horizontal lines
            if (a.Width > a.Height * 2.0 ||
                b.Width > b.Height * 2.0)
            {
                return false;
            }

            double minWidth = Math.Min(
                a.Width,
                b.Width
            );

            double maxWidth = Math.Max(
                a.Width,
                b.Width
            );

            if (minWidth <= 0)
                return false;

            // Width similarity
            if (minWidth / maxWidth <
                MinWidthSimilarity)
            {
                return false;
            }

            // Horizontal alignment
            int overlap = Math.Max(
                0,
                Math.Min(a.Right, b.Right) -
                Math.Max(a.X, b.X)
            );

            double overlapRatio =
                overlap / minWidth;

            if (overlapRatio <
                MinHorizontalOverlap)
            {
                return false;
            }

            // Horizontal center distance
            double centerA =
                a.X + a.Width / 2.0;

            double centerB =
                b.X + b.Width / 2.0;

            double centerDistance =
                Math.Abs(centerA - centerB);

            if (centerDistance >
                maxWidth * MaxCenterOffset)
            {
                return false;
            }

            // Vertical gap between regions
            int verticalGap = Math.Max(
                0,
                Math.Max(a.Y, b.Y) -
                Math.Min(a.Bottom, b.Bottom)
            );

            if (verticalGap >
                maxWidth * MaxVerticalGap)
            {
                return false;
            }

            // Verify vertical arrangement
            double centerYA =
                a.Y + a.Height / 2.0;

            double centerYB =
                b.Y + b.Height / 2.0;

            double verticalDistance =
                Math.Abs(centerYA - centerYB);

            if (verticalDistance <
                centerDistance * 1.5)
            {
                return false;
            }

            Rect combined = Union(a, b);

            return combined.Height >=
                   combined.Width * 1.5;
        }

        private static Rect Union(Rect a, Rect b)
        {
            int left = Math.Min(a.X, b.X);
            int top = Math.Min(a.Y, b.Y);

            int right = Math.Max(a.Right, b.Right);
            int bottom = Math.Max(a.Bottom, b.Bottom);

            return new Rect(
                left,
                top,
                right - left,
                bottom - top
            );
        }
    }
}
