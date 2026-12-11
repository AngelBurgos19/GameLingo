using System;
using GameLingo.Models;

namespace GameLingo.Services
{
    public enum RecognitionQuality
    {
        Rejected,
        Temporary,
        Persistent
    }

    public static class RecognitionQualityService
    {
        private const double TranslationAverage = 0.75;
        private const double TranslationMinimum = 0.40;
        private const double PersistentAverage = 0.90;
        private const double PersistentMinimum = 0.70;

        public static RecognitionQuality Evaluate(RecognitionResult result)
        {
            if (result.IsEmpty ||
                !double.IsFinite(result.Confidence) ||
                !double.IsFinite(result.MinConfidence))
                return RecognitionQuality.Rejected;

            if (result.Confidence < TranslationAverage ||
                result.MinConfidence < TranslationMinimum)
                return RecognitionQuality.Rejected;

            if (result.Confidence >= PersistentAverage &&
                result.MinConfidence >= PersistentMinimum)
                return RecognitionQuality.Persistent;

            return RecognitionQuality.Temporary;
        }
    }
}
