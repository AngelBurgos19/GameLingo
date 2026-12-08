
using System;
using System.Collections.Generic;
using OpenCvSharp;

namespace GameLingo.Services
{
    public static class TextBlockSelector
    {
        public static Rect? Select(
            IEnumerable<Rect> regions,
            int cursorX,
            int cursorY,
            double maxDistance = 15)
        {
            Rect? selected = null;

            double bestDistance = double.MaxValue;
            long bestArea = long.MaxValue;

            foreach (var region in regions)
            {
                double dx = Math.Max(
                    0,
                    Math.Max(
                        region.X - cursorX,
                        cursorX - (region.Right - 1)
                    )
                );

                double dy = Math.Max(
                    0,
                    Math.Max(
                        region.Y - cursorY,
                        cursorY - (region.Bottom - 1)
                    )
                );

                double distance = Math.Sqrt(
                    dx * dx + dy * dy
                );

                long area =
                    (long)region.Width * region.Height;

                if (distance > maxDistance)
                    continue;

                if (distance < bestDistance ||
                    (distance == bestDistance &&
                     area < bestArea))
                {
                    bestDistance = distance;
                    bestArea = area;
                    selected = region;
                }
            }

            return selected;
        }
    }
}
