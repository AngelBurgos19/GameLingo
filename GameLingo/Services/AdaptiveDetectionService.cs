
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using Rect = OpenCvSharp.Rect;

namespace GameLingo.Services
{
    public sealed class AdaptiveDetectionService
    {
        private const int InitialWidth = 480;
        private const int InitialHeight = 480;

        private readonly ScreenCaptureService _screenCapture;
        private readonly TextDetectionService _textDetector;

        public AdaptiveDetectionService(
            ScreenCaptureService screenCapture,
            TextDetectionService textDetector)
        {
            _screenCapture = screenCapture;
            _textDetector = textDetector;
        }

        public sealed class DetectionResult : IDisposable
        {
            public Bitmap Bitmap { get; }

            public Rectangle Bounds { get; }

            public List<Rect> Regions { get; }

            public Rect? SelectedRegion { get; }

            public int LocalX { get; }

            public int LocalY { get; }

            public int ExpansionCount { get; internal set; }

            public DetectionResult(
                Bitmap bitmap,
                Rectangle bounds,
                List<Rect> regions,
                Rect? selectedRegion,
                int localX,
                int localY)
            {
                Bitmap = bitmap;
                Bounds = bounds;
                Regions = regions;
                SelectedRegion = selectedRegion;
                LocalX = localX;
                LocalY = localY;
            }

            public void Dispose()
            {
                Bitmap.Dispose();
            }
        }

        public DetectionResult Detect(int cursorX, int cursorY)
        {
            Rectangle screenBounds =
                ScreenBoundsService.GetBounds(
                    cursorX,
                    cursorY
                );

            Rectangle initialBounds = new Rectangle(
                cursorX - InitialWidth / 2,
                cursorY - InitialHeight / 2,
                InitialWidth,
                InitialHeight
            );

            initialBounds = Rectangle.Intersect(
                initialBounds,
                screenBounds
            );

            DetectionResult current = DetectRegion(
                initialBounds,
                cursorX,
                cursorY
            );

            try
            {
                for (int attempt = 0;
                     attempt < AdaptiveCaptureService.MaxAttempts;
                     attempt++)
                {
                    if (!current.SelectedRegion.HasValue)
                        break;

                    var geometry = TextGeometryService.Analyze(
                        current.SelectedRegion.Value,
                        current.Bounds.Width,
                        current.Bounds.Height
                    );

                    Debug.WriteLine("[Adaptive Capture]");

                    Debug.WriteLine(
                        $"Orientation: {geometry.Orientation}"
                    );

                    Debug.WriteLine(
                        $"Character size: " +
                        $"{geometry.CharacterSize:F1} px"
                    );

                    Debug.WriteLine(
                        $"Safety margin: {geometry.SafetyMargin}"
                    );

                    Debug.WriteLine(
                        $"Expand left: {geometry.ExpandLeft}"
                    );

                    Debug.WriteLine(
                        $"Expand right: {geometry.ExpandRight}"
                    );

                    Debug.WriteLine(
                        $"Expand top: {geometry.ExpandTop}"
                    );

                    Debug.WriteLine(
                        $"Expand bottom: {geometry.ExpandBottom}"
                    );

                    if (!geometry.NeedsExpansion)
                    {
                        Debug.WriteLine(
                            "No expansion required."
                        );

                        break;
                    }

                    Rectangle? nextBounds =
                        AdaptiveCaptureService.CalculateNextCapture(
                            current.Bounds,
                            current.SelectedRegion.Value,
                            screenBounds
                        );

                    if (!nextBounds.HasValue)
                    {
                        Debug.WriteLine(
                            "Expansion limit reached."
                        );

                        break;
                    }

                    if (!nextBounds.Value.Contains(cursorX, cursorY))
                    {
                        Debug.WriteLine(
                            "Expansion would exclude cursor."
                        );

                        break;
                    }

                    Debug.WriteLine(
                        $"Attempt: {attempt + 1}/" +
                        $"{AdaptiveCaptureService.MaxAttempts}"
                    );

                    Debug.WriteLine(
                        $"New capture: " +
                        $"{nextBounds.Value.Width}x" +
                        $"{nextBounds.Value.Height}"
                    );

                    DetectionResult next;

                    try
                    {
                        next = DetectRegion(
                            nextBounds.Value,
                            cursorX,
                            cursorY
                        );
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine(
                            $"Adaptive detection failed: {ex.Message}"
                        );

                        break;
                    }

                    if (!next.SelectedRegion.HasValue)
                    {
                        next.Dispose();

                        Debug.WriteLine(
                            "No text found after expansion. " +
                            "Keeping previous capture."
                        );

                        break;
                    }

                    if (!IsBetterRegion(current, next))
                    {
                        next.Dispose();

                        Debug.WriteLine(
                            "Expansion did not improve region. " +
                            "Keeping previous capture."
                        );

                        break;
                    }

                    next.ExpansionCount =
                        current.ExpansionCount + 1;

                    current.Dispose();

                    current = next;

                    Debug.WriteLine(
                        "Adaptive capture accepted."
                    );
                }

                return current;
            }
            catch
            {
                current.Dispose();
                throw;
            }
        }

        private DetectionResult DetectRegion(
            Rectangle bounds,
            int cursorX,
            int cursorY)
        {
            Bitmap bitmap =
                _screenCapture.CaptureRegion(bounds);

            try
            {
                var output = _textDetector.Detect(bitmap);

                var regions = TextPostprocessor.Process(
                    output,
                    bitmap.Width,
                    bitmap.Height
                );

                int localX = cursorX - bounds.X;
                int localY = cursorY - bounds.Y;

                var selected = TextBlockSelector.Select(
                    regions,
                    localX,
                    localY
                );

                return new DetectionResult(
                    bitmap,
                    bounds,
                    regions,
                    selected,
                    localX,
                    localY
                );
            }
            catch
            {
                bitmap.Dispose();
                throw;
            }
        }

        private static bool IsBetterRegion(
            DetectionResult previous,
            DetectionResult next)
        {
            if (!previous.SelectedRegion.HasValue ||
                !next.SelectedRegion.HasValue)
            {
                return false;
            }

            Rect oldRegion = previous.SelectedRegion.Value;
            Rect newRegion = next.SelectedRegion.Value;

            var oldGeometry = TextGeometryService.Analyze(
                oldRegion,
                previous.Bounds.Width,
                previous.Bounds.Height
            );

            var newGeometry = TextGeometryService.Analyze(
                newRegion,
                next.Bounds.Width,
                next.Bounds.Height
            );

            if (oldGeometry.Orientation != newGeometry.Orientation)
                return false;

            bool vertical =
                oldGeometry.Orientation ==
                TextGeometryService.TextOrientation.Vertical;

            int oldLength = vertical
                ? oldRegion.Height
                : oldRegion.Width;

            int newLength = vertical
                ? newRegion.Height
                : newRegion.Width;

            var oldScreenRegion = new Rectangle(
                previous.Bounds.X + oldRegion.X,
                previous.Bounds.Y + oldRegion.Y,
                oldRegion.Width,
                oldRegion.Height
            );

            var newScreenRegion = new Rectangle(
                next.Bounds.X + newRegion.X,
                next.Bounds.Y + newRegion.Y,
                newRegion.Width,
                newRegion.Height
            );

            Rectangle intersection = Rectangle.Intersect(
                oldScreenRegion,
                newScreenRegion
            );

            double oldArea =
                (double)oldRegion.Width * oldRegion.Height;

            double overlap =
                intersection.Width *
                (double)intersection.Height / oldArea;

            // Avoid switching to unrelated text.
            if (overlap < 0.70)
                return false;

            // Avoid accepting a significantly wider column
            // or taller horizontal line.
            int oldThickness = vertical
                ? oldRegion.Width
                : oldRegion.Height;

            int newThickness = vertical
                ? newRegion.Width
                : newRegion.Height;

            if (newThickness > oldThickness * 1.5)
                return false;

            double minimumGrowth = Math.Max(
                4.0,
                oldGeometry.CharacterSize * 0.25
            );

            bool grew =
                newLength >= oldLength + minimumGrowth;

            bool resolvedBoundary =
                oldGeometry.NeedsExpansion &&
                !newGeometry.NeedsExpansion &&
                newLength >= oldLength * 0.95;

            return grew || resolvedBoundary;
        }
    }
}
