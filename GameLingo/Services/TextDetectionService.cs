
using System;
using System.IO;
using Microsoft.ML.OnnxRuntime;
using System.Drawing;
using System.Linq;
using Microsoft.ML.OnnxRuntime.Tensors;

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
        }

        public DenseTensor<float> Detect(Bitmap bitmap)
        {
            var tensor = ImagePreprocessor.Process(bitmap);

            string inputName = _session.InputMetadata.Keys.First();

            var inputs = new[]
            {
        NamedOnnxValue.CreateFromTensor(
            inputName,
            tensor
        )
    };

            using var results = _session.Run(inputs);

            var output = results.First().AsTensor<float>();

            return new DenseTensor<float>(
                output.ToArray(),
                output.Dimensions.ToArray()
            );
        }
        public void Dispose()
        {
            _session.Dispose();
        }
    }
}
