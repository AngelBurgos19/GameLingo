
using System;
using System.Text;
using System.Collections.Generic;
using Microsoft.ML.OnnxRuntime.Tensors;
using GameLingo.Models;

namespace GameLingo.Services
{
    public static class CTCDecoder
    {
        private const int BlankIndex = 0;

        public static string Decode(
            Tensor<float> output,
            string[] characters)
        {
            return DecodeWithConfidence(
                output,
                characters
            ).Text;
        }

        public static RecognitionResult DecodeWithConfidence(
            Tensor<float> output,
            string[] characters)
        {
            if (output.Rank != 3 ||
                output.Dimensions[0] != 1)
            {
                throw new InvalidOperationException(
                    "Invalid recognition output shape."
                );
            }

            int timeSteps = output.Dimensions[1];
            int classCount = output.Dimensions[2];

            if (classCount != characters.Length + 2)
            {
                throw new InvalidOperationException(
                    "Character dictionary size mismatch."
                );
            }

            if (timeSteps == 0)
                return RecognitionResult.Empty;

            // Use contiguous tensor memory.
            DenseTensor<float> dense =
                output is DenseTensor<float> existing &&
                !existing.IsReversedStride
                    ? existing
                    : output.ToDenseTensor();

            // Handle tensors with reversed strides.
            if (dense.IsReversedStride)
            {
                var contiguous = new DenseTensor<float>(
                    new[] { 1, timeSteps, classCount }
                );

                for (int t = 0; t < timeSteps; t++)
                {
                    for (int c = 0; c < classCount; c++)
                    {
                        contiguous[0, t, c] = output[0, t, c];
                    }
                }

                dense = contiguous;
            }

            ReadOnlySpan<float> buffer = dense.Buffer.Span;

            var result = new StringBuilder(timeSteps);

            var confidences =
                new List<CharacterConfidence>(timeSteps);

            int previousIndex = BlankIndex;
            double runConfidence = 0;

            for (int t = 0; t < timeSteps; t++)
            {
                ReadOnlySpan<float> row = buffer.Slice(
                    t * classCount,
                    classCount
                );

                int bestIndex = BlankIndex;
                float bestScore = float.NegativeInfinity;

                // Find the most probable character.
                for (int c = 0; c < row.Length; c++)
                {
                    float score = row[c];

                    if (!float.IsFinite(score))
                    {
                        throw new InvalidOperationException(
                            "Invalid OCR output value."
                        );
                    }

                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestIndex = c;
                    }
                }

                // The current recognition model outputs
                // probabilities directly.
                double confidence = bestIndex != BlankIndex
                    ? Math.Clamp(bestScore, 0f, 1f)
                    : 0;

                if (bestIndex != previousIndex)
                {
                    AppendCharacter(
                        previousIndex,
                        runConfidence,
                        characters,
                        result,
                        confidences
                    );

                    previousIndex = bestIndex;
                    runConfidence = confidence;
                }
                else if (bestIndex != BlankIndex)
                {
                    runConfidence = Math.Max(
                        runConfidence,
                        confidence
                    );
                }
            }

            // Flush the last CTC character.
            AppendCharacter(
                previousIndex,
                runConfidence,
                characters,
                result,
                confidences
            );

            if (confidences.Count == 0)
                return RecognitionResult.Empty;

            double total = 0;
            double minimum = 1;
            int count = 0;

            foreach (var character in confidences)
            {
                // Ignore whitespace in aggregate confidence.
                if (string.IsNullOrWhiteSpace(
                    character.Character))
                {
                    continue;
                }

                total += character.Confidence;

                minimum = Math.Min(
                    minimum,
                    character.Confidence
                );

                count++;
            }

            return new RecognitionResult(
                result.ToString(),
                count > 0 ? total / count : 0,
                count > 0 ? minimum : 0,
                confidences.AsReadOnly()
            );
        }

        private static void AppendCharacter(
            int index,
            double confidence,
            string[] characters,
            StringBuilder result,
            List<CharacterConfidence> confidences)
        {
            if (index == BlankIndex)
                return;

            int characterIndex = index - 1;

            string character;

            if (characterIndex < characters.Length)
            {
                character = characters[characterIndex];
            }
            else if (characterIndex == characters.Length)
            {
                character = " ";
            }
            else
            {
                return;
            }

            result.Append(character);

            confidences.Add(
                new CharacterConfidence(
                    character,
                    confidence
                )
            );
        }
    }
}
