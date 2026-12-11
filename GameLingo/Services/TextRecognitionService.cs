
using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Drawing;
using Microsoft.ML.OnnxRuntime;
using YamlDotNet.RepresentationModel;
using GameLingo.Models;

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
            Comparison,
            Automatic
        }

        public VerticalRecognitionMode VerticalMode
        {
            get;
            set;
        } = VerticalRecognitionMode.Automatic;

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

        // Compatibility with MainWindow.
        public string Recognize(Bitmap bitmap)
        {
            return RecognizeWithConfidence(bitmap).Text;
        }

        public RecognitionResult RecognizeWithConfidence(
            Bitmap bitmap)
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

            RecognitionResult result;

            if (!isVertical)
            {
                result = RecognizeInternal(bitmap);
            }
            else
            {
                result = VerticalMode switch
                {
                    VerticalRecognitionMode.Rotation =>
                        RecognizeRotated(bitmap),

                    VerticalRecognitionMode.Reconstruction =>
                        RecognizeReconstructed(bitmap, out _)
                        ?? RecognizeRotated(bitmap),

                    VerticalRecognitionMode.Comparison =>
                        CompareVerticalMethods(bitmap),

                    VerticalRecognitionMode.Automatic =>
                        RecognizeAutomatic(bitmap),

                    _ => RecognizeRotated(bitmap)
                };
            }

            stopwatch.Stop();

            LogResult("OCR", result);

            Debug.WriteLine(
                $"Recognition time: " +
                $"{stopwatch.ElapsedMilliseconds} ms"
            );

            return result;
        }

        private RecognitionResult RecognizeRotated(
            Bitmap bitmap)
        {
            var stopwatch = Stopwatch.StartNew();

            using var rotated =
                (Bitmap)bitmap.Clone();

            rotated.RotateFlip(
                RotateFlipType.Rotate270FlipNone
            );

            var result = RecognizeInternal(rotated);

            stopwatch.Stop();

            LogResult("Rotation", result);

            Debug.WriteLine(
                $"[Rotation] Time: " +
                $"{stopwatch.ElapsedMilliseconds} ms"
            );

            return result;
        }

        private RecognitionResult? RecognizeReconstructed(
    Bitmap bitmap,
    out int estimatedCharacters)
        {
            estimatedCharacters = 0;

            var stopwatch = Stopwatch.StartNew();

            try
            {
                using var reconstructed =
                    VerticalTextPreprocessor.Process(
                        bitmap,
                        out estimatedCharacters
                    );

                if (reconstructed == null)
                {
                    Debug.WriteLine(
                        "[Reconstruction] Segmentation failed."
                    );

                    return null;
                }

                long preprocessingTime =
                    stopwatch.ElapsedMilliseconds;

                var result =
                    RecognizeInternal(reconstructed);

                stopwatch.Stop();

                LogResult("Reconstruction", result);

                Debug.WriteLine(
                    $"[Reconstruction] Estimated characters: " +
                    $"{estimatedCharacters}"
                );

                Debug.WriteLine(
                    $"[Reconstruction] Preprocessing: " +
                    $"{preprocessingTime} ms"
                );

                Debug.WriteLine(
                    $"[Reconstruction] Total time: " +
                    $"{stopwatch.ElapsedMilliseconds} ms"
                );

                return result.IsEmpty
                    ? null
                    : result;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    $"[Reconstruction] Error: {ex}"
                );

                return null;
            }
        }

        private RecognitionResult CompareVerticalMethods(
    Bitmap bitmap)
        {
            Debug.WriteLine(
                "========== VERTICAL OCR COMPARISON =========="
            );

            var rotation =
                RecognizeRotated(bitmap);

            var reconstruction =
                RecognizeReconstructed(
                    bitmap,
                    out int estimatedCharacters
                );

            Debug.WriteLine(
                $"Method A: {rotation.Text}"
            );

            Debug.WriteLine(
                $"Method A confidence: " +
                $"{rotation.Confidence:P2}"
            );

            Debug.WriteLine(
                $"Method B: " +
                $"{reconstruction?.Text ?? "(failed)"}"
            );

            Debug.WriteLine(
                $"Method B confidence: " +
                $"{reconstruction?.Confidence:P2}"
            );

            var candidate = RecognitionSelector.Select(
                rotation,
                reconstruction,
                estimatedCharacters
            );

            Debug.WriteLine(
                $"Suggested result: {candidate.Text}"
            );

            Debug.WriteLine(
                $"Suggested confidence: " +
                $"{candidate.Confidence:P2}"
            );

            Debug.WriteLine(
                $"Results match: " +
                $"{string.Equals(
                    rotation.Text,
                    reconstruction?.Text,
                    StringComparison.Ordinal)}"
            );

            var actualResult = !rotation.IsEmpty
                ? rotation
                : reconstruction ?? RecognitionResult.Empty;

            Debug.WriteLine(
                $"Actual result: {actualResult.Text}"
            );

            Debug.WriteLine(
                "============================================="
            );

            return actualResult;
        }

        private RecognitionResult RecognizeAutomatic(
            Bitmap bitmap)
        {
            var rotation =
                RecognizeRotated(bitmap);

            var reconstruction =
                RecognizeReconstructed(
                    bitmap,
                    out int estimatedCharacters
                );

            return RecognitionSelector.Select(
                rotation,
                reconstruction,
                estimatedCharacters
            );
        }

        private RecognitionResult RecognizeInternal(
            Bitmap bitmap)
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

            var decoderStopwatch = Stopwatch.StartNew();

            var recognition = CTCDecoder.DecodeWithConfidence(
                output,
                _characters
            );

            decoderStopwatch.Stop();

            Debug.WriteLine(
                $"[CTC] Decode time: " +
                $"{decoderStopwatch.Elapsed.TotalMilliseconds:F3} ms"
            );

            return recognition;
        }

        private static void LogResult(
            string method,
            RecognitionResult result)
        {
            Debug.WriteLine(
                $"[{method}] Result: {result.Text}"
            );

            Debug.WriteLine(
                $"[{method}] Confidence: " +
                $"{result.Confidence:P2}"
            );

            Debug.WriteLine(
                $"[{method}] Minimum confidence: " +
                $"{result.MinConfidence:P2}"
            );

            Debug.WriteLine(
                $"[{method}] Characters: " +
                $"{result.CharacterCount}"
            );

#if DEBUG
            foreach (var character in result.Characters)
            {
                Debug.WriteLine(
                    $"[{method}] '{character.Character}': " +
                    $"{character.Confidence:P2}"
                );
            }
#endif
        }

        public void Dispose()
        {
            _session.Dispose();
        }
    }
}
