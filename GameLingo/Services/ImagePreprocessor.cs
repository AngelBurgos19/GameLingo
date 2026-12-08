using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace GameLingo.Services
{
    public static class ImagePreprocessor
    {
        public static DenseTensor<float> Process(
            Bitmap source,
            int width = 640,
            int height = 352)
        {
            using var resized = new Bitmap(
                width,
                height,
                PixelFormat.Format24bppRgb
            );

            using (var graphics = Graphics.FromImage(resized))
            {
                graphics.DrawImage(
                    source, 0, 0, width, height
                );
            }

            var tensor = new DenseTensor<float>(
                new[] { 1, 3, height, width }
            );

            var data = resized.LockBits(
                new Rectangle(0, 0, width, height),
                ImageLockMode.ReadOnly,
                PixelFormat.Format24bppRgb
            );

            try
            {
                byte[] row = new byte[width * 3];

                for (int y = 0; y < height; y++)
                {
                    Marshal.Copy(
                        IntPtr.Add(data.Scan0, y * data.Stride),
                        row,
                        0,
                        row.Length
                    );

                    for (int x = 0; x < width; x++)
                    {
                        int index = x * 3;

                        float b = row[index] / 255f;
                        float g = row[index + 1] / 255f;
                        float r = row[index + 2] / 255f;

                        tensor[0, 0, y, x] =
                            (b - 0.485f) / 0.229f;

                        tensor[0, 1, y, x] =
                            (g - 0.456f) / 0.224f;

                        tensor[0, 2, y, x] =
                            (r - 0.406f) / 0.225f;
                    }
                }
            }
            finally
            {
                resized.UnlockBits(data);
            }

            return tensor;
        }
    }
}