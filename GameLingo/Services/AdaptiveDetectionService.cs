
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using Rect = OpenCvSharp.Rect;

namespace GameLingo.Services
{
    public sealed class AdaptiveDetectionService
    {
        private const int InitialWidth = 320;
        private const int InitialHeight = 320;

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

            Debug.WriteLine(
                $"[Adaptive] Initial capture: " +
                $"{initialBounds.Width}x{initialBounds.Height}"
            );

            var initialStopwatch = Stopwatch.StartNew();
            DetectionResult current = DetectRegion(
                initialBounds,
                cursorX,
                cursorY
            );
            initialStopwatch.Stop();

            Debug.WriteLine(
                $"[Adaptive] Initial detection: " +
                $"{initialStopwatch.Elapsed.TotalMilliseconds:F2} ms"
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
                            "No valid additional capture available."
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
                        cursorY,
                        current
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
            int cursorY,
            DetectionResult? previous = null
            )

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

                Rect? selected;

                if (previous?.SelectedRegion != null)
                {
                    selected = SelectMatchingRegion(
                        previous,
                        regions,
                        bounds
                    );
                }
                else
                {
                    selected = TextBlockSelector.Select(
                        regions,
                        localX,
                        localY
                    );
                }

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




        private static Rect? SelectMatchingRegion(
            DetectionResult previous,
            IEnumerable<Rect> candidates,
            Rectangle newBounds)
        {
            if (!previous.SelectedRegion.HasValue)
                return null;

            Rect oldRegion =
                previous.SelectedRegion.Value;

            var oldGeometry = TextGeometryService.Analyze(
                oldRegion,
                previous.Bounds.Width,
                previous.Bounds.Height
            );

            bool vertical =
                oldGeometry.Orientation ==
                TextGeometryService.TextOrientation.Vertical;

            var oldScreenRegion = new Rectangle(
                previous.Bounds.X + oldRegion.X,
                previous.Bounds.Y + oldRegion.Y,
                oldRegion.Width,
                oldRegion.Height
            );

            double oldArea =
                (double)oldRegion.Width * oldRegion.Height;

            if (oldArea <= 0)
                return null;

            int oldThickness = vertical
                ? oldRegion.Width
                : oldRegion.Height;

            int oldLength = vertical
                ? oldRegion.Height
                : oldRegion.Width;

            Rect? bestRegion = null;
            double bestScore = double.NegativeInfinity;

            foreach (var candidate in candidates)
            {
                var geometry = TextGeometryService.Analyze(
                    candidate,
                    newBounds.Width,
                    newBounds.Height
                );

                if (geometry.Orientation != oldGeometry.Orientation)
                    continue;

                var screenRegion = new Rectangle(
                    newBounds.X + candidate.X,
                    newBounds.Y + candidate.Y,
                    candidate.Width,
                    candidate.Height
                );

                var intersection = Rectangle.Intersect(
                    oldScreenRegion,
                    screenRegion
                );

                double overlap =
                    intersection.Width *
                    (double)intersection.Height / oldArea;

                if (overlap < 0.70)
                    continue;

                int thickness = vertical
                    ? candidate.Width
                    : candidate.Height;

                if (thickness > oldThickness * 1.5)
                    continue;

                int length = vertical
                    ? candidate.Height
                    : candidate.Width;

                double growth = Math.Clamp(
                    (double)(length - oldLength) /
                    Math.Max(1, oldLength),
                    -1.0,
                    2.0
                );

                double oldCenter = vertical
                    ? oldScreenRegion.Left +
                      oldScreenRegion.Width / 2.0
                    : oldScreenRegion.Top +
                      oldScreenRegion.Height / 2.0;

                double newCenter = vertical
                    ? screenRegion.Left +
                      screenRegion.Width / 2.0
                    : screenRegion.Top +
                      screenRegion.Height / 2.0;

                double centerOffset =
                    Math.Abs(oldCenter - newCenter) /
                    Math.Max(1, oldThickness);

                double score =
                    overlap * 2.0 +
                    growth * 0.5 -
                    centerOffset;

                if (score > bestScore)
                {
                    bestScore = score;
                    bestRegion = candidate;
                }
            }

            if (bestRegion.HasValue)
            {
                Debug.WriteLine(
                    $"[Region matching] Score: {bestScore:F3}"
                );
            }
            else
            {
                Debug.WriteLine(
                    "[Region matching] No compatible region."
                );
            }

            return bestRegion;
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
