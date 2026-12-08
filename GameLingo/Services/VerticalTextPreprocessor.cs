
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using OpenCvSharp;

using Rectangle = System.Drawing.Rectangle;
using Size = OpenCvSharp.Size;

namespace GameLingo.Services
{
    public static class VerticalTextPreprocessor
    {
        private const int MaxCharacters = 128;

        public static Bitmap? Process(Bitmap source)
        {
            if (source.Width < 3 || source.Height < 3)
                return null;

            using var stream = new MemoryStream();

            source.Save(stream, ImageFormat.Png);

            using var image = Cv2.ImDecode(
                stream.ToArray(),
                ImreadModes.Color
            );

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

            // Ensure foreground pixels are white.
            double whiteRatio =
                (double)Cv2.CountNonZero(binary) /
                (binary.Rows * binary.Cols);

            if (whiteRatio > 0.5)
            {
                Cv2.BitwiseNot(binary, binary);
            }

            // Estimate character size using
            // the width of the foreground.
            using var points = new Mat();

            Cv2.FindNonZero(binary, points);

            if (points.Empty())
                return null;

            var foreground = Cv2.BoundingRect(points);

            double characterSize = Math.Clamp(
                foreground.Width,
                3,
                source.Width
            );

            var projection = CalculateProjection(binary);

            var segments = FindSegments(
                projection,
                characterSize,
                source.Width
            );

            if (segments.Count < 2 ||
                segments.Count > MaxCharacters)
            {
                Debug.WriteLine(
                    "Vertical segmentation unavailable."
                );

                return null;
            }

            Debug.WriteLine(
                $"Estimated character size: " +
                $"{characterSize:F1} px"
            );

            Debug.WriteLine(
                $"Vertical segments: {segments.Count}"
            );

            foreach (var segment in segments)
            {
                Debug.WriteLine(
                    $"Segment: Y={segment.Start}, " +
                    $"Height={segment.Height}"
                );
            }

            return Reconstruct(
                source,
                segments,
                characterSize
            );
        }

        private static int[] CalculateProjection(Mat binary)
        {
            var projection = new int[binary.Rows];

            for (int y = 0; y < binary.Rows; y++)
            {
                using var row = binary.Row(y);

                projection[y] = Cv2.CountNonZero(row);
            }

            return projection;
        }

        private static List<Segment> FindSegments(
            int[] projection,
            double characterSize,
            int imageWidth)
        {
            var segments = new List<Segment>();

            int threshold = Math.Max(
                1,
                (int)Math.Round(imageWidth * 0.015)
            );

            int maxInternalGap = Math.Max(
                1,
                (int)Math.Round(characterSize * 0.08)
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
                else if (start >= 0 &&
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

            return MergeSmallSegments(
                segments,
                characterSize
            );
        }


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

                int gap = current.Start - previous.End;

                int combinedHeight =
                    current.End - previous.Start;

                bool bothSmall =
                    previous.Height <= characterSize * 0.45 &&
                    current.Height <= characterSize * 0.45;

                bool closeEnough =
                    gap <= characterSize * 0.25;

                bool fitsCharacter =
                    combinedHeight <= characterSize * 1.20;

                if (bothSmall &&
                    closeEnough &&
                    fitsCharacter)
                {
                    merged[^1] = new Segment(
                        previous.Start,
                        current.End
                    );

                    Debug.WriteLine(
                        $"Merged character components: " +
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


        private static Bitmap? Reconstruct(
            Bitmap source,
            List<Segment> segments,
            double characterSize)
        {
            int tallest = segments.Max(s => s.Height);

            // Reject probable joined characters.
            if (tallest > characterSize * 1.8)
            {
                Debug.WriteLine(
                    "Vertical segmentation rejected: " +
                    "possible joined characters."
                );

                return null;
            }

            int padding = Math.Max(
                2,
                (int)Math.Round(characterSize * 0.08)
            );

            int cellSize = Math.Max(
                source.Width,
                tallest
            ) + padding * 2;

            int spacing = Math.Max(
                1,
                (int)Math.Round(characterSize * 0.04)
            );

            int outputWidth =
                cellSize * segments.Count +
                spacing * (segments.Count - 1);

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
                        0,
                        segment.Start,
                        source.Width,
                        segment.Height
                    );

                    var destinationRect = new Rectangle(
                        x + (cellSize - source.Width) / 2,
                        (cellSize - segment.Height) / 2,
                        source.Width,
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
                    $"Reconstructed image: " +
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

        private static Color EstimateBackground(Bitmap source)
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
