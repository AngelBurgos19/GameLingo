
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using OpenCvSharp;

using Rectangle = System.Drawing.Rectangle;

namespace GameLingo.Services
{
    public static class VerticalTextPreprocessor
    {
        private const int MaxCharacters = 128;

        private const double MaxSegmentHeight = 1.55;
        private const double MinSplitHeight = 0.40;
        private const double MaxValleyRatio = 0.30;

        public static Bitmap? Process(Bitmap source)
        {
            return Process(source, out _);
        }

        public static Bitmap? Process(
            Bitmap source,
            out int estimatedCharacters)
        {
            estimatedCharacters = 0;

            if (source.Width < 3 || source.Height < 3)
                return null;

            var stopwatch = Stopwatch.StartNew();

            using var stream = new MemoryStream();

            source.Save(stream, ImageFormat.Png);

            using var image = Cv2.ImDecode(
                stream.ToArray(),
                ImreadModes.Color
            );

            if (image.Empty())
                return null;

            using var gray = new Mat();

            Cv2.CvtColor(
                image,
                gray,
                ColorConversionCodes.BGR2GRAY
            );

            using var binary = new Mat();

            Cv2.Threshold(
                gray,
                binary,
                0,
                255,
                ThresholdTypes.Binary |
                ThresholdTypes.Otsu
            );

            double whiteRatio =
                (double)Cv2.CountNonZero(binary) /
                (binary.Rows * binary.Cols);

            if (whiteRatio > 0.5)
                Cv2.BitwiseNot(binary, binary);

            using var points = new Mat();

            Cv2.FindNonZero(binary, points);

            if (points.Empty())
                return null;

            var foreground = Cv2.BoundingRect(points);

            double characterSize =
                EstimateCharacterSize(
                    binary,
                    foreground
                );

            var projection =
                CalculateProjection(binary);

            var segments = FindSegments(
                projection,
                characterSize,
                foreground.Width
            );

            Debug.WriteLine(
                $"[Vertical V2] Character size: " +
                $"{characterSize:F1} px"
            );

            Debug.WriteLine(
                $"[Vertical V2] Initial segments: " +
                $"{segments.Count}"
            );

            segments = MergeSmallSegments(
                segments,
                characterSize
            );

            segments = SplitLargeSegments(
                segments,
                projection,
                characterSize
            );

            if (!ValidateSegments(
                segments,
                characterSize))
            {
                Debug.WriteLine(
                    "[Vertical V2] Segmentation rejected."
                );

                return null;
            }

            Debug.WriteLine(
                $"[Vertical V2] Final segments: " +
                $"{segments.Count}"
            );

            foreach (var segment in segments)
            {
                Debug.WriteLine(
                    $"[Vertical V2] Segment: " +
                    $"Y={segment.Start}, " +
                    $"Height={segment.Height}"
                );
            }

            var result = Reconstruct(
                source,
                segments,
                characterSize,
                foreground
            );

            // NEW: expose the estimated character count.
            estimatedCharacters = segments.Count;

            stopwatch.Stop();

            Debug.WriteLine(
                $"[Vertical V2] Preprocessing time: " +
                $"{stopwatch.Elapsed.TotalMilliseconds:F2} ms"
            );

            return result;
        }

        // --------------------------------------------
        // Character size estimation
        // --------------------------------------------

        private static double EstimateCharacterSize(
            Mat binary,
            OpenCvSharp.Rect foreground)
        {
            double referenceWidth =
                Math.Max(3, foreground.Width);

            using var labels = new Mat();
            using var stats = new Mat();
            using var centroids = new Mat();

            int count = Cv2.ConnectedComponentsWithStats(
                binary,
                labels,
                stats,
                centroids
            );

            var sizes = new List<double>();

            // Component zero represents the background.
            for (int i = 1; i < count; i++)
            {
                int width = stats.At<int>(i, 2);
                int height = stats.At<int>(i, 3);
                int area = stats.At<int>(i, 4);

                if (area < 4)
                    continue;

                if (width < referenceWidth * 0.40)
                    continue;

                if (height < referenceWidth * 0.40)
                    continue;

                if (height > referenceWidth * 1.40)
                    continue;

                if (width > height * 2.5 ||
                    height > width * 2.5)
                {
                    continue;
                }

                sizes.Add(
                    Math.Max(width, height)
                );
            }

            if (sizes.Count < 2)
            {
                Debug.WriteLine(
                    "[Vertical V2] Using foreground width."
                );

                return referenceWidth;
            }

            sizes.Sort();

            double median = Median(sizes);

            double estimatedSize =
                median * 0.70 +
                referenceWidth * 0.30;

            estimatedSize = Math.Clamp(
                estimatedSize,
                referenceWidth * 0.55,
                referenceWidth * 1.25
            );

            Debug.WriteLine(
                $"[Vertical V2] Valid components: " +
                $"{sizes.Count}"
            );

            Debug.WriteLine(
                $"[Vertical V2] Component median: " +
                $"{median:F1} px"
            );

            return estimatedSize;
        }

        private static double Median(List<double> values)
        {
            int middle = values.Count / 2;

            if (values.Count % 2 != 0)
                return values[middle];

            return (
                values[middle - 1] +
                values[middle]
            ) / 2.0;
        }

        // --------------------------------------------
        // Horizontal projection
        // --------------------------------------------

        private static int[] CalculateProjection(
            Mat binary)
        {
            using var reduced = new Mat();

            Cv2.Reduce(
                binary,
                reduced,
                ReduceDimension.Column,
                ReduceTypes.Sum,
                MatType.CV_32S
            );

            var projection = new int[binary.Rows];

            for (int y = 0; y < binary.Rows; y++)
            {
                projection[y] =
                    reduced.At<int>(y, 0) / 255;
            }

            return projection;
        }

        // --------------------------------------------
        // Initial segmentation
        // --------------------------------------------

        private static List<Segment> FindSegments(
            int[] projection,
            double characterSize,
            int foregroundWidth)
        {
            var segments = new List<Segment>();

            int threshold = Math.Max(
                1,
                (int)Math.Round(
                    foregroundWidth * 0.015
                )
            );

            int maxInternalGap = Math.Max(
                1,
                (int)Math.Round(
                    characterSize * 0.04
                )
            );

            int start = -1;
            int lastForeground = -1;

            for (int y = 0; y < projection.Length; y++)
            {
                bool hasForeground =
                    projection[y] >= threshold;

                if (hasForeground)
                {
                    if (start < 0)
                        start = y;

                    lastForeground = y;
                }
                else if (
                    start >= 0 &&
                    y - lastForeground > maxInternalGap)
                {
                    segments.Add(
                        new Segment(
                            start,
                            lastForeground + 1
                        )
                    );

                    start = -1;
                    lastForeground = -1;
                }
            }

            if (start >= 0)
            {
                segments.Add(
                    new Segment(
                        start,
                        lastForeground + 1
                    )
                );
            }

            return segments;
        }

        // --------------------------------------------
        // Merge fragmented characters
        // --------------------------------------------

        private static List<Segment> MergeSmallSegments(
            List<Segment> segments,
            double characterSize)
        {
            var merged = new List<Segment>();

            foreach (var current in segments)
            {
                if (merged.Count == 0)
                {
                    merged.Add(current);
                    continue;
                }

                var previous = merged[^1];

                int gap =
                    current.Start - previous.End;

                int combinedHeight =
                    current.End - previous.Start;

                bool bothSmall =
                    previous.Height <= characterSize * 0.45 &&
                    current.Height <= characterSize * 0.45;

                bool tinyComponent =
                    Math.Min(
                        previous.Height,
                        current.Height
                    ) <= characterSize * 0.18;

                bool closeEnough =
                    gap <= characterSize * 0.25;

                bool veryClose =
                    gap <= characterSize * 0.08;

                bool fitsCharacter =
                    combinedHeight <= characterSize * 1.15;

                bool shouldMerge =
                    fitsCharacter &&
                    (
                        (bothSmall && closeEnough) ||
                        (tinyComponent && veryClose)
                    );

                if (shouldMerge)
                {
                    merged[^1] = new Segment(
                        previous.Start,
                        current.End
                    );

                    Debug.WriteLine(
                        $"[Vertical V2] Merged: " +
                        $"{previous.Height} + " +
                        $"{gap} + " +
                        $"{current.Height} = " +
                        $"{combinedHeight} px"
                    );
                }
                else
                {
                    merged.Add(current);
                }
            }

            return merged;
        }

        // --------------------------------------------
        // Split joined characters
        // --------------------------------------------

        private static List<Segment> SplitLargeSegments(
            List<Segment> segments,
            int[] projection,
            double characterSize)
        {
            var result = new List<Segment>();

            foreach (var segment in segments)
            {
                SplitSegment(
                    segment,
                    projection,
                    characterSize,
                    result,
                    depth: 0
                );
            }

            return result;
        }

        private static void SplitSegment(
            Segment segment,
            int[] projection,
            double characterSize,
            List<Segment> result,
            int depth)
        {
            if (segment.Height <=
                characterSize * MaxSegmentHeight ||
                depth >= 8)
            {
                result.Add(segment);
                return;
            }

            int? splitPosition = FindBestSplit(
                segment,
                projection,
                characterSize
            );

            if (!splitPosition.HasValue)
            {
                Debug.WriteLine(
                    $"[Vertical V2] No reliable split: " +
                    $"{segment.Height} px"
                );

                result.Add(segment);
                return;
            }

            int split = splitPosition.Value;

            var first = TrimSegment(
                new Segment(segment.Start, split),
                projection
            );

            var second = TrimSegment(
                new Segment(split, segment.End),
                projection
            );

            if (first.Height <
                    characterSize * MinSplitHeight ||
                second.Height <
                    characterSize * MinSplitHeight)
            {
                result.Add(segment);
                return;
            }

            Debug.WriteLine(
                $"[Vertical V2] Split: " +
                $"{segment.Height} -> " +
                $"{first.Height} + " +
                $"{second.Height} px"
            );

            SplitSegment(
                first,
                projection,
                characterSize,
                result,
                depth + 1
            );

            SplitSegment(
                second,
                projection,
                characterSize,
                result,
                depth + 1
            );
        }

        private static int? FindBestSplit(
            Segment segment,
            int[] projection,
            double characterSize)
        {
            int estimatedCount = Math.Max(
                2,
                (int)Math.Round(
                    segment.Height / characterSize
                )
            );

            double expectedPosition =
                segment.Start +
                (double)segment.Height /
                estimatedCount;

            int searchRadius = Math.Max(
                2,
                (int)Math.Round(
                    characterSize * 0.30
                )
            );

            int minimumHeight = Math.Max(
                1,
                (int)Math.Ceiling(
                    characterSize * MinSplitHeight
                )
            );

            int start = Math.Max(
                segment.Start + minimumHeight,
                (int)expectedPosition - searchRadius
            );

            int end = Math.Min(
                segment.End - minimumHeight,
                (int)expectedPosition + searchRadius
            );

            if (start > end)
                return null;

            int peak = 0;

            for (int y = segment.Start;
                y < segment.End;
                y++)
            {
                peak = Math.Max(
                    peak,
                    projection[y]
                );
            }

            if (peak == 0)
                return null;

            double bestCost =
                double.PositiveInfinity;

            int bestPosition = -1;

            for (int y = start; y <= end; y++)
            {
                double density =
                    (
                        (double)projection[y - 1] +
                        projection[y]
                    ) / (2.0 * peak);

                if (density > MaxValleyRatio)
                    continue;

                double distance =
                    Math.Abs(
                        y - expectedPosition
                    ) / characterSize;

                double cost =
                    density + distance * 0.35;

                if (cost < bestCost)
                {
                    bestCost = cost;
                    bestPosition = y;
                }
            }

            return bestPosition >= 0
                ? bestPosition
                : null;
        }

        private static Segment TrimSegment(
            Segment segment,
            int[] projection)
        {
            int start = segment.Start;
            int end = segment.End;

            while (start < end &&
                   projection[start] == 0)
            {
                start++;
            }

            while (end > start &&
                   projection[end - 1] == 0)
            {
                end--;
            }

            return new Segment(start, end);
        }

        // --------------------------------------------
        // Geometry validation
        // --------------------------------------------

        private static bool ValidateSegments(
            List<Segment> segments,
            double characterSize)
        {
            if (segments.Count < 2 ||
                segments.Count > MaxCharacters)
            {
                return false;
            }

            int previousEnd = -1;

            foreach (var segment in segments)
            {
                if (segment.Height <= 0)
                    return false;

                if (segment.Start < previousEnd)
                    return false;

                if (segment.Height >
                    characterSize * 1.65)
                {
                    Debug.WriteLine(
                        "[Vertical V2] Oversized segment: " +
                        $"{segment.Height} px"
                    );

                    return false;
                }

                previousEnd = segment.End;
            }

            return true;
        }

        // --------------------------------------------
        // Horizontal reconstruction
        // --------------------------------------------

        private static Bitmap Reconstruct(
            Bitmap source,
            List<Segment> segments,
            double characterSize,
            OpenCvSharp.Rect foreground)
        {
            int tallest = segments.Max(
                s => s.Height
            );

            int padding = Math.Max(
                2,
                (int)Math.Round(
                    characterSize * 0.08
                )
            );

            int cropLeft = Math.Max(
                0,
                foreground.X - padding
            );

            int cropRight = Math.Min(
                source.Width,
                foreground.Right + padding
            );

            int cropWidth =
                cropRight - cropLeft;

            int cellSize = Math.Max(
                cropWidth,
                Math.Max(
                    tallest,
                    (int)Math.Ceiling(characterSize)
                )
            ) + padding * 2;

            int spacing = Math.Max(
                1,
                (int)Math.Round(
                    characterSize * 0.04
                )
            );

            int outputWidth = checked(
                cellSize * segments.Count +
                spacing * (segments.Count - 1)
            );

            var result = new Bitmap(
                outputWidth,
                cellSize,
                PixelFormat.Format24bppRgb
            );

            try
            {
                using var graphics =
                    Graphics.FromImage(result);

                graphics.Clear(
                    EstimateBackground(source)
                );

                int x = 0;

                foreach (var segment in segments)
                {
                    var sourceRect = new Rectangle(
                        cropLeft,
                        segment.Start,
                        cropWidth,
                        segment.Height
                    );

                    var destinationRect = new Rectangle(
                        x + (cellSize - cropWidth) / 2,
                        (cellSize - segment.Height) / 2,
                        cropWidth,
                        segment.Height
                    );

                    graphics.DrawImage(
                        source,
                        destinationRect,
                        sourceRect,
                        GraphicsUnit.Pixel
                    );

                    x += cellSize + spacing;
                }

                Debug.WriteLine(
                    $"[Vertical V2] Reconstructed image: " +
                    $"{result.Width}x{result.Height}"
                );

                return result;
            }
            catch
            {
                result.Dispose();
                throw;
            }
        }

        private static Color EstimateBackground(
            Bitmap source)
        {
            var colors = new[]
            {
                source.GetPixel(0, 0),

                source.GetPixel(
                    source.Width - 1,
                    0
                ),

                source.GetPixel(
                    0,
                    source.Height - 1
                ),

                source.GetPixel(
                    source.Width - 1,
                    source.Height - 1
                )
            };

            return Color.FromArgb(
                (int)colors.Average(c => c.R),
                (int)colors.Average(c => c.G),
                (int)colors.Average(c => c.B)
            );
        }

        private readonly record struct Segment(
            int Start,
            int End
        )
        {
            public int Height => End - Start;
        }
    }
}
