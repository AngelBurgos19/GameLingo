using System;
using System.Diagnostics;
using System.Linq;
using System.Globalization;
using System.Text;
using GameLingo.Models;

namespace GameLingo.Services
{
    public static class RecognitionSelector
    {
        private const double AverageWeight = 0.40;
        private const double MinimumWeight = 0.15;
        private const double CoverageWeight = 0.35;
        private const double QualityWeight = 0.10;

        private const double MinimumImprovement = 0.02;

        public static RecognitionResult Select(
            RecognitionResult rotation,
            RecognitionResult? reconstruction,
            int estimatedCharacters)
        {
            Debug.WriteLine(
                "========== OCR SELECTOR V2 =========="
            );

            Debug.WriteLine(
                $"[Selector] Estimated characters: " +
                $"{estimatedCharacters}"
            );

            if (reconstruction == null ||
                reconstruction.IsEmpty)
            {
                Debug.WriteLine(
                    "[Selector] Reconstruction unavailable."
                );

                Debug.WriteLine(
                    "[Selector] Winner: Rotation"
                );

                return rotation;
            }

            if (rotation.IsEmpty)
            {
                Debug.WriteLine(
                    "[Selector] Rotation unavailable."
                );

                Debug.WriteLine(
                    "[Selector] Winner: Reconstruction"
                );

                return reconstruction;
            }

            double rotationScore = CalculateScore(
                rotation,
                estimatedCharacters
            );

            double reconstructionScore = CalculateScore(
                reconstruction,
                estimatedCharacters
            );

            LogCandidate(
                "Rotation",
                rotation,
                estimatedCharacters,
                rotationScore
            );

            LogCandidate(
                "Reconstruction",
                reconstruction,
                estimatedCharacters,
                reconstructionScore
            );

            double improvement =
                reconstructionScore - rotationScore;

            Debug.WriteLine(
                $"[Selector] Improvement: " +
                $"{improvement:P2}"
            );

            if (improvement > MinimumImprovement)
            {
                Debug.WriteLine(
                    "[Selector] Winner: Reconstruction"
                );

                return reconstruction;
            }

            Debug.WriteLine(
                "[Selector] Winner: Rotation"
            );

            return rotation;
        }

        public static double CalculateScore(
            RecognitionResult result,
            int estimatedCharacters)
        {
            if (result.IsEmpty)
                return 0;

            double average = NormalizeConfidence(
                result.Confidence
            );

            double minimum = NormalizeConfidence(
                result.MinConfidence
            );

            double quality = CalculateTextQuality(
                result
            );

            // Fallback when segmentation is unavailable.
            if (estimatedCharacters <= 0)
            {
                return (
                    average * AverageWeight +
                    minimum * MinimumWeight +
                    quality * QualityWeight
                ) / (
                    AverageWeight +
                    MinimumWeight +
                    QualityWeight
                );
            }

            double coverage = CalculateCoverage(
                result,
                estimatedCharacters
            );

            return
                average * AverageWeight +
                minimum * MinimumWeight +
                coverage * CoverageWeight +
                quality * QualityWeight;
        }

        public static double CalculateCoverage(
            RecognitionResult result,
            int estimatedCharacters)
        {
            if (result.IsEmpty ||
                estimatedCharacters <= 0)
            {
                return 0;
            }

            int recognizedCharacters =
                CountRecognizedCharacters(result);

            if (recognizedCharacters <= 0)
                return 0;

            // Penalize both missing and excess characters.
            double smaller = Math.Min(
                recognizedCharacters,
                estimatedCharacters
            );

            double larger = Math.Max(
                recognizedCharacters,
                estimatedCharacters
            );

            return smaller / larger;
        }

        public static double CalculateTextQuality(
            RecognitionResult result)
        {
            if (result.IsEmpty)
                return 0;

            int total = 0;
            int valid = 0;

            foreach (var rune in result.Text.EnumerateRunes())
            {
                if (Rune.IsWhiteSpace(rune))
                    continue;

                total++;

                if (IsValidCharacter(rune))
                    valid++;
            }

            if (total == 0)
                return 0;

            return (double)valid / total;
        }

        private static bool IsValidCharacter(Rune rune)
        {
            // Unicode replacement character.
            if (rune.Value == 0xFFFD)
                return false;

            var category =
                Rune.GetUnicodeCategory(rune);

            return category switch
            {
                UnicodeCategory.Control => false,
                UnicodeCategory.Format => false,
                UnicodeCategory.PrivateUse => false,
                UnicodeCategory.OtherNotAssigned => false,
                UnicodeCategory.Surrogate => false,

                _ => true
            };
        }

        private static int CountRecognizedCharacters(
            RecognitionResult result)
        {
            return result.Characters.Count(
                character =>
                    !string.IsNullOrWhiteSpace(
                        character.Character
                    )
            );
        }

        private static double NormalizeConfidence(
            double confidence)
        {
            if (!double.IsFinite(confidence))
                return 0;

            return Math.Clamp(
                confidence,
                0.0,
                1.0
            );
        }

        private static void LogCandidate(
            string method,
            RecognitionResult result,
            int estimatedCharacters,
            double score)
        {
            Debug.WriteLine(
                $"[Selector] {method} text: " +
                $"{result.Text}"
            );

            Debug.WriteLine(
                $"[Selector] {method} characters: " +
                $"{CountRecognizedCharacters(result)}"
            );

            Debug.WriteLine(
                $"[Selector] {method} confidence: " +
                $"{result.Confidence:P2}"
            );

            Debug.WriteLine(
                $"[Selector] {method} minimum: " +
                $"{result.MinConfidence:P2}"
            );

            Debug.WriteLine(
                $"[Selector] {method} coverage: " +
                $"{CalculateCoverage(result, estimatedCharacters):P2}"
            );

            Debug.WriteLine(
                $"[Selector] {method} quality: " +
                $"{CalculateTextQuality(result):P2}"
            );

            Debug.WriteLine(
                $"[Selector] {method} score: " +
                $"{score:P2}"
            );
        }
    }
}