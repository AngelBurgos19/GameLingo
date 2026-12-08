
using System;
using System.IO;
using Microsoft.ML.OnnxRuntime;
using System.Drawing;
using System.Linq;
using Microsoft.ML.OnnxRuntime.Tensors;
using System.Diagnostics;

namespace GameLingo.Services
{
    public class TextDetectionService : IDisposable
    {
        private readonly InferenceSession _session;

        public TextDetectionService()
        {
            string modelPath = Path.Combine(
                AppContext.BaseDirectory,
                "AIModels",
                "det.onnx"
            );

            if (!File.Exists(modelPath))
            {
                throw new FileNotFoundException(
                    "Detection model not found.",
                    modelPath
                );
            }

            using var options = new SessionOptions
            {
                GraphOptimizationLevel =
                    GraphOptimizationLevel.ORT_ENABLE_ALL,

                IntraOpNumThreads = 2,
                InterOpNumThreads = 1
            };

            _session = new InferenceSession(
                    modelPath,
                    options
                );

            foreach (var input in _session.InputMetadata)
            {
                Debug.WriteLine(
                    $"Detection input: {input.Key} " +
                    string.Join(", ", input.Value.Dimensions)
                );
            }

            foreach (var output in _session.OutputMetadata)
            {
                Debug.WriteLine(
                    $"Detection output: {output.Key} " +
                    string.Join(", ", output.Value.Dimensions)
                );
            }
        }


        public DenseTensor<float> Detect(Bitmap bitmap)
        {
            var stopwatch = Stopwatch.StartNew();

            var tensor = ImagePreprocessor.Process(bitmap);

            Debug.WriteLine(
                $"Capture size: {bitmap.Width}x{bitmap.Height}"
            );

            Debug.WriteLine(
                $"Detection tensor: " +
                string.Join(", ", tensor.Dimensions.ToArray())
            );

            long preprocessingTime = stopwatch.ElapsedMilliseconds;

            string inputName = _session.InputMetadata.Keys.First();

            var inputs = new[]
            {
        NamedOnnxValue.CreateFromTensor(
            inputName,
            tensor
        )
    };

            stopwatch.Restart();

            using var results = _session.Run(inputs);

            var output = results.First().AsTensor<float>();

            var result = new DenseTensor<float>(
                output.ToArray(),
                output.Dimensions.ToArray()
            );

            stopwatch.Stop();

            Debug.WriteLine(
                $"Preprocessing time: {preprocessingTime} ms"
            );

            Debug.WriteLine(
                $"Detection inference + output copy: " +
                $"{stopwatch.ElapsedMilliseconds} ms"
            );

            return result;
        }

        public void Dispose()
        {
            _session.Dispose();
        }
    }
}
