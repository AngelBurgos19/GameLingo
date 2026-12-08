using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.ML.OnnxRuntime.Tensors;
using OpenCvSharp;

namespace GameLingo.Services
{
    public static class TextPostprocessor
    {
        public static List<Rect> Process(
            Tensor<float> output,
            int originalWidth,
            int originalHeight,
            float threshold = 0.3f)
        {
            int height = output.Dimensions[2];
            int width = output.Dimensions[3];

            using var mask = new Mat(
                height,
                width,
                MatType.CV_8UC1
            );

            // Convert probabilities into a binary mask
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float probability =
                        output[0, 0, y, x];

                    mask.Set<byte>(
                        y,
                        x,
                        probability >= threshold
                            ? (byte)255
                            : (byte)0
                    );
                }
            }

            // Find text contours
            Cv2.FindContours(
                mask,
                out Point[][] contours,
                out HierarchyIndex[] hierarchy,
                RetrievalModes.External,
                ContourApproximationModes.ApproxSimple
            );

            var rawRegions = new List<Rect>();

            int inputWidth =
                ImagePreprocessor.AlignDimension(originalWidth);

            int inputHeight =
                ImagePreprocessor.AlignDimension(originalHeight);

            float scaleX =
                (float)inputWidth / width;

            float scaleY =
                (float)inputHeight / height;

            foreach (var contour in contours)
            {
                Rect box = Cv2.BoundingRect(contour);

                // Ignore small regions
                if (box.Width < 5 || box.Height < 5)
                    continue;

                int left = Math.Max(
                    0,
                    (int)(box.X * scaleX)
                );

                int top = Math.Max(
                    0,
                    (int)(box.Y * scaleY)
                );

                int right = Math.Min(
                    originalWidth,
                    (int)Math.Ceiling(
                        box.Right * scaleX
                    )
                );

                int bottom = Math.Min(
                    originalHeight,
                    (int)Math.Ceiling(
                        box.Bottom * scaleY
                    )
                );

                if (right <= left || bottom <= top)
                    continue;

                rawRegions.Add(new Rect(
                    left,
                    top,
                    right - left,
                    bottom - top
                ));
            }

            // Merge vertical fragments
            var mergedRegions =
                TextRegionMerger.MergeVertical(
                    rawRegions
                );

            Debug.WriteLine(
                $"Raw regions: {rawRegions.Count}"
            );

            Debug.WriteLine(
                $"Merged regions: {mergedRegions.Count}"
            );

            var regions = new List<Rect>();

            foreach (var box in mergedRegions)
            {
                // Use the shortest side for padding
                int padding = Math.Max(
                    2,
                    Math.Min(box.Width, box.Height) / 3
                );

                int left = Math.Max(
                    0,
                    box.X - padding
                );

                int top = Math.Max(
                    0,
                    box.Y - padding
                );

                int right = Math.Min(
                    originalWidth,
                    box.Right + padding
                );

                int bottom = Math.Min(
                    originalHeight,
                    box.Bottom + padding
                );

                regions.Add(new Rect(
                    left,
                    top,
                    right - left,
                    bottom - top
                ));
            }

            return regions;
        }
    }
}
