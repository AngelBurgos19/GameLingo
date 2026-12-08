
using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Drawing;
using Microsoft.ML.OnnxRuntime;
using YamlDotNet.RepresentationModel;

namespace GameLingo.Services
{
    public class TextRecognitionService : IDisposable
    {
        private readonly InferenceSession _session;
        private readonly string[] _characters;

        public enum VerticalRecognitionMode
        {
            Rotation,
            Reconstruction,
            Comparison
        }

        public VerticalRecognitionMode VerticalMode
        {
            get;
            set;
        } = VerticalRecognitionMode.Comparison;

        public TextRecognitionService()
        {
            string directory = Path.Combine(
                AppContext.BaseDirectory,
                "AIModels"
            );

            string modelPath = Path.Combine(
                directory,
                "rec.onnx"
            );

            string configPath = Path.Combine(
                directory,
                "rec.yml"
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

            Debug.WriteLine(
                $"Vertical recognition mode: {VerticalMode}"
            );
        }

        private static string[] LoadCharacters(string path)
        {
            using var reader = File.OpenText(path);

            var yaml = new YamlStream();

            yaml.Load(reader);

            var root = (YamlMappingNode)
                yaml.Documents[0].RootNode;

            var postProcess = (YamlMappingNode)
                root.Children[
                    new YamlScalarNode("PostProcess")
                ];

            var dictionary = (YamlSequenceNode)
                postProcess.Children[
                    new YamlScalarNode("character_dict")
                ];

            return dictionary.Children
                .Cast<YamlScalarNode>()
                .Select(node => node.Value ?? "")
                .ToArray();
        }

        public string Recognize(Bitmap bitmap)
        {
            var stopwatch = Stopwatch.StartNew();

            bool isVertical =
                TextOrientationService.IsVertical(bitmap);

            Debug.WriteLine(
                $"Text region: {bitmap.Width}x{bitmap.Height}"
            );

            Debug.WriteLine(
                $"Orientation: " +
                $"{(isVertical ? "Vertical" : "Horizontal")}"
            );

            string text;

            if (!isVertical)
            {
                text = RecognizeInternal(bitmap);
            }
            else
            {
                text = VerticalMode switch
                {
                    VerticalRecognitionMode.Rotation =>
                        RecognizeRotated(bitmap),

                    VerticalRecognitionMode.Reconstruction =>
                        RecognizeReconstructed(bitmap)
                        ?? RecognizeRotated(bitmap),

                    VerticalRecognitionMode.Comparison =>
                        CompareVerticalMethods(bitmap),

                    _ => RecognizeRotated(bitmap)
                };
            }

            stopwatch.Stop();

            Debug.WriteLine(
                $"Recognized text: {text}"
            );

            Debug.WriteLine(
                $"Recognition time: " +
                $"{stopwatch.ElapsedMilliseconds} ms"
            );

            return text;
        }

        private string RecognizeRotated(Bitmap bitmap)
        {
            var stopwatch = Stopwatch.StartNew();

            using var rotated =
                (Bitmap)bitmap.Clone();

            rotated.RotateFlip(
                RotateFlipType.Rotate270FlipNone
            );

            string text = RecognizeInternal(rotated);

            stopwatch.Stop();

            Debug.WriteLine(
                $"[Rotation] Result: {text}"
            );

            Debug.WriteLine(
                $"[Rotation] Time: " +
                $"{stopwatch.ElapsedMilliseconds} ms"
            );

            return text;
        }

        private string? RecognizeReconstructed(Bitmap bitmap)
        {
            var stopwatch = Stopwatch.StartNew();

            try
            {
                using var reconstructed =
                    VerticalTextPreprocessor.Process(bitmap);

                if (reconstructed == null)
                {
                    Debug.WriteLine(
                        "[Reconstruction] Segmentation failed."
                    );

                    return null;
                }

                long preprocessingTime =
                    stopwatch.ElapsedMilliseconds;

                string text =
                    RecognizeInternal(reconstructed);

                stopwatch.Stop();

                Debug.WriteLine(
                    $"[Reconstruction] Result: {text}"
                );

                Debug.WriteLine(
                    $"[Reconstruction] Preprocessing: " +
                    $"{preprocessingTime} ms"
                );

                Debug.WriteLine(
                    $"[Reconstruction] Total time: " +
                    $"{stopwatch.ElapsedMilliseconds} ms"
                );

                return string.IsNullOrWhiteSpace(text)
                    ? null
                    : text;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    $"[Reconstruction] Error: {ex}"
                );

                return null;
            }
        }

        private string CompareVerticalMethods(Bitmap bitmap)
        {
            Debug.WriteLine(
                "========== VERTICAL OCR COMPARISON =========="
            );

            string rotation =
                RecognizeRotated(bitmap);

            string? reconstruction =
                RecognizeReconstructed(bitmap);

            Debug.WriteLine(
                $"Method A: {rotation}"
            );

            Debug.WriteLine(
                $"Method B: {reconstruction ?? "(failed)"}"
            );

            Debug.WriteLine(
                $"Results match: " +
                $"{string.Equals(rotation, reconstruction, StringComparison.Ordinal)}"
            );

            Debug.WriteLine(
                "============================================="
            );

            // Keep the existing method as the default
            // until reconstruction accuracy is validated.
            if (!string.IsNullOrWhiteSpace(rotation))
                return rotation;

            return reconstruction ?? string.Empty;
        }

        private string RecognizeInternal(Bitmap bitmap)
        {
            var tensor =
                RecognitionPreprocessor.Process(bitmap);

            var inputs = new[]
            {
                NamedOnnxValue.CreateFromTensor(
                    "x",
                    tensor
                )
            };

            using var results = _session.Run(inputs);

            var output =
                results.First().AsTensor<float>();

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
