
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace GameLingo.Services
{
    public static class RecognitionPreprocessor
    {
        private const int TargetHeight = 48;
        private const int MaxWidth = 1600;

        public static DenseTensor<float> Process(Bitmap source)
        {
            double ratio =
                (double)source.Width / source.Height;

            int resizedWidth = Math.Max(
                1,
                (int)Math.Ceiling(TargetHeight * ratio)
            );

            resizedWidth = Math.Min(resizedWidth, MaxWidth);

            int targetWidth = Math.Max(
                320,
                ((resizedWidth + 7) / 8) * 8
            );

            using var resized = new Bitmap(
                resizedWidth,
                TargetHeight,
                PixelFormat.Format24bppRgb
            );

            using (var graphics = Graphics.FromImage(resized))
            {
                graphics.InterpolationMode =
                    System.Drawing.Drawing2D
                        .InterpolationMode.Bilinear;

                graphics.DrawImage(
                    source,
                    0,
                    0,
                    resizedWidth,
                    TargetHeight
                );
            }

            var tensor = new DenseTensor<float>(
                new[] { 1, 3, TargetHeight, targetWidth }
            );

            var data = resized.LockBits(
                new Rectangle(
                    0, 0, resizedWidth, TargetHeight
                ),
                ImageLockMode.ReadOnly,
                PixelFormat.Format24bppRgb
            );

            try
            {
                byte[] row = new byte[resizedWidth * 3];

                for (int y = 0; y < TargetHeight; y++)
                {
                    Marshal.Copy(
                        IntPtr.Add(data.Scan0, y * data.Stride),
                        row,
                        0,
                        row.Length
                    );

                    for (int x = 0; x < resizedWidth; x++)
                    {
                        int index = x * 3;

                        // BGR channel order
                        tensor[0, 0, y, x] =
                            row[index] / 127.5f - 1f;

                        tensor[0, 1, y, x] =
                            row[index + 1] / 127.5f - 1f;

                        tensor[0, 2, y, x] =
                            row[index + 2] / 127.5f - 1f;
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
