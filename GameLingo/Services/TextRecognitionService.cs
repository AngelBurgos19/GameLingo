using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using Microsoft.ML.OnnxRuntime;
using YamlDotNet.RepresentationModel;

namespace GameLingo.Services
{
    public class TextRecognitionService : IDisposable
    {
        private readonly InferenceSession _session;
        private readonly string[] _characters;

        public TextRecognitionService()
        {
            string directory = Path.Combine(
                AppContext.BaseDirectory,
                "AIModels"
            );

            string modelPath = Path.Combine(
                directory, "rec.onnx"
            );

            string configPath = Path.Combine(
                directory, "rec.yml"
            );

            _characters = LoadCharacters(configPath);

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

            Debug.WriteLine(
                $"Characters: {_characters.Length}"
            );

            foreach (var input in _session.InputMetadata)
            {
                Debug.WriteLine(
                    $"Recognition input: {input.Key} " +
                    string.Join(", ", input.Value.Dimensions)
                );
            }

            foreach (var output in _session.OutputMetadata)
            {
                Debug.WriteLine(
                    $"Recognition output: {output.Key} " +
                    string.Join(", ", output.Value.Dimensions)
                );
            }
        }

        private static string[] LoadCharacters(string path)
        {
            using var reader = File.OpenText(path);

            var yaml = new YamlStream();
            yaml.Load(reader);

            var root = (YamlMappingNode)
                yaml.Documents[0].RootNode;

            var postProcess = (YamlMappingNode)
                root.Children[new YamlScalarNode("PostProcess")];

            var dictionary = (YamlSequenceNode)
                postProcess.Children[
                    new YamlScalarNode("character_dict")
                ];

            return dictionary.Children
                .Cast<YamlScalarNode>()
                .Select(node => node.Value ?? "")
                .ToArray();
        }


        public string Recognize(System.Drawing.Bitmap bitmap)
        {
            var stopwatch = Stopwatch.StartNew();

            bool isVertical =
                TextOrientationService.IsVertical(bitmap);

            Debug.WriteLine(
                $"Text region: {bitmap.Width}x{bitmap.Height}"
            );

            Debug.WriteLine(
                $"Orientation: {(isVertical ? "Vertical" : "Horizontal")}"
            );

            string text;

            if (isVertical)
            {
                using var rotated =
                    (System.Drawing.Bitmap)bitmap.Clone();

                rotated.RotateFlip(
                    System.Drawing.RotateFlipType.Rotate270FlipNone
                );

                text = RecognizeInternal(rotated);
            }
            else
            {
                text = RecognizeInternal(bitmap);
            }

            stopwatch.Stop();

            Debug.WriteLine($"Recognized text: {text}");

            Debug.WriteLine(
                $"Recognition time: {stopwatch.ElapsedMilliseconds} ms"
            );

            return text;
        }

        private string RecognizeInternal(
            System.Drawing.Bitmap bitmap)
        {
            var tensor =
                RecognitionPreprocessor.Process(bitmap);

            var inputs = new[]
            {
        NamedOnnxValue.CreateFromTensor("x", tensor)
    };

            using var results = _session.Run(inputs);

            var output = results.First().AsTensor<float>();

            return CTCDecoder.Decode(
                output,
                _characters
            );
        }

        public void Dispose()
        {
            _session.Dispose();
        }
    }
}