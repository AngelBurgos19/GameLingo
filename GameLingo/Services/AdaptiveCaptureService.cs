
using System;
using System.Diagnostics;
using System.Drawing;
using OpenCvSharp;

namespace GameLingo.Services
{
    public static class AdaptiveCaptureService
    {
        public const int MaxAttempts = 2;

        private const int MaxLength = 1600;
        private const int MinThickness = 96;

        private const double CrossMarginFactor = 0.75;
        private const double ExpansionFactor = 6.0;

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

            bool vertical =
                geometry.Orientation ==
                TextGeometryService.TextOrientation.Vertical;

            bool horizontal =
                geometry.Orientation ==
                TextGeometryService.TextOrientation.Horizontal;

            if (!vertical && !horizontal)
                return null;

            var selectedScreenRegion = new Rectangle(
                currentCapture.X + selectedRegion.X,
                currentCapture.Y + selectedRegion.Y,
                selectedRegion.Width,
                selectedRegion.Height
            );

            int expansion = Math.Max(
                1,
                (int)Math.Ceiling(
                    geometry.CharacterSize * ExpansionFactor
                )
            );

            int crossMargin = Math.Max(
                8,
                (int)Math.Ceiling(
                    geometry.CharacterSize * CrossMarginFactor
                )
            );

            int mainStart = vertical
                ? currentCapture.Top
                : currentCapture.Left;

            int mainEnd = vertical
                ? currentCapture.Bottom
                : currentCapture.Right;

            int screenStart = vertical
                ? screenBounds.Top
                : screenBounds.Left;

            int screenEnd = vertical
                ? screenBounds.Bottom
                : screenBounds.Right;

            bool expandStart = vertical
                ? geometry.ExpandTop
                : geometry.ExpandLeft;

            bool expandEnd = vertical
                ? geometry.ExpandBottom
                : geometry.ExpandRight;

            int currentLength = mainEnd - mainStart;

            int remainingBudget =
                MaxLength - currentLength;

            if (remainingBudget <= 0)
            {
                Debug.WriteLine(
                    "[Capture] Maximum length reached."
                );

                return null;
            }

            int availableStart = Math.Max(
                0,
                mainStart - screenStart
            );

            int availableEnd = Math.Max(
                0,
                screenEnd - mainEnd
            );

            int requestedStart = expandStart
                ? Math.Min(expansion, availableStart)
                : 0;

            int requestedEnd = expandEnd
                ? Math.Min(expansion, availableEnd)
                : 0;

            var (growStart, growEnd) = DistributeExpansion(
                requestedStart,
                requestedEnd,
                remainingBudget
            );

            if (growStart == 0 && growEnd == 0)
            {
                Debug.WriteLine(
                    "[Capture] No additional screen space."
                );

                return null;
            }

            mainStart -= growStart;
            mainEnd += growEnd;

            int crossStart = vertical
                ? selectedScreenRegion.Left - crossMargin
                : selectedScreenRegion.Top - crossMargin;

            int crossEnd = vertical
                ? selectedScreenRegion.Right + crossMargin
                : selectedScreenRegion.Bottom + crossMargin;

            int crossLength = crossEnd - crossStart;

            if (crossLength < MinThickness)
            {
                int missing = MinThickness - crossLength;

                crossStart -= missing / 2;
                crossEnd += missing - missing / 2;
            }

            Rectangle nextCapture;

            if (vertical)
            {
                nextCapture = Rectangle.FromLTRB(
                    crossStart,
                    mainStart,
                    crossEnd,
                    mainEnd
                );
            }
            else
            {
                nextCapture = Rectangle.FromLTRB(
                    mainStart,
                    crossStart,
                    mainEnd,
                    crossEnd
                );
            }

            nextCapture = Rectangle.Intersect(
                nextCapture,
                screenBounds
            );

            if (nextCapture.Width <= 0 ||
                nextCapture.Height <= 0)
            {
                return null;
            }

            if (nextCapture.Width > MaxLength ||
                nextCapture.Height > MaxLength)
            {
                Debug.WriteLine(
                    "[Capture] Invalid final dimensions."
                );

                return null;
            }

            if (!nextCapture.Contains(selectedScreenRegion))
            {
                Debug.WriteLine(
                    "[Capture] Selected region would be clipped."
                );

                return null;
            }

            if (nextCapture == currentCapture)
                return null;

            Debug.WriteLine(
                $"[Capture] Requested expansion: " +
                $"{requestedStart} / {requestedEnd} px"
            );

            Debug.WriteLine(
                $"[Capture] Applied expansion: " +
                $"{growStart} / {growEnd} px"
            );

            Debug.WriteLine(
                $"[Capture] Remaining budget: " +
                $"{remainingBudget} px"
            );

            Debug.WriteLine(
                $"[Capture] Previous: " +
                $"{currentCapture.Width}x" +
                $"{currentCapture.Height}"
            );

            Debug.WriteLine(
                $"[Capture] Next: " +
                $"{nextCapture.Width}x" +
                $"{nextCapture.Height}"
            );

            return nextCapture;
        }

        private static (int Start, int End) DistributeExpansion(
            int requestedStart,
            int requestedEnd,
            int budget)
        {
            int totalRequested =
                requestedStart + requestedEnd;

            if (totalRequested <= budget)
            {
                return (
                    requestedStart,
                    requestedEnd
                );
            }

            double ratio =
                (double)budget / totalRequested;

            int growStart = Math.Min(
                requestedStart,
                (int)Math.Floor(requestedStart * ratio)
            );

            int growEnd = Math.Min(
                requestedEnd,
                (int)Math.Floor(requestedEnd * ratio)
            );

            int remaining =
                budget - growStart - growEnd;

            int extraStart = Math.Min(
                remaining,
                requestedStart - growStart
            );

            growStart += extraStart;
            remaining -= extraStart;

            int extraEnd = Math.Min(
                remaining,
                requestedEnd - growEnd
            );

            growEnd += extraEnd;

            return (growStart, growEnd);
        }
    }
}
