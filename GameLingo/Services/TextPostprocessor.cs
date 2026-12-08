using System;
using System.Collections.Generic;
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
                    float probability = output[0, 0, y, x];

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

            var regions = new List<Rect>();

            float scaleX = (float)originalWidth / width;
            float scaleY = (float)originalHeight / height;

            foreach (var contour in contours)
            {
                Rect box = Cv2.BoundingRect(contour);

                // Ignore small regions
                if (box.Width < 5 || box.Height < 5)
                    continue;

                // Expand the detected region
                int padding = Math.Max(2, box.Height / 3);

                int left = Math.Max(
                    0,
                    (int)((box.X - padding) * scaleX)
                );

                int top = Math.Max(
                    0,
                    (int)((box.Y - padding) * scaleY)
                );

                int right = Math.Min(
                    originalWidth,
                    (int)Math.Ceiling(
                        (box.Right + padding) * scaleX)
                );

                int bottom = Math.Min(
                    originalHeight,
                    (int)Math.Ceiling(
                        (box.Bottom + padding) * scaleY)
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