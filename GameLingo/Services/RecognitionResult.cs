
using System;
using System.Collections.Generic;

namespace GameLingo.Models
{
    public sealed record CharacterConfidence(
        string Character,
        double Confidence
    );

    public sealed record RecognitionResult(
        string Text,
        double Confidence,
        double MinConfidence,
        IReadOnlyList<CharacterConfidence> Characters
    )
    {
        public bool IsEmpty =>
            string.IsNullOrWhiteSpace(Text);

        public int CharacterCount =>
            Characters.Count;

        public static RecognitionResult Empty { get; } =
            new RecognitionResult(
                string.Empty,
                0,
                0,
                Array.Empty<CharacterConfidence>()
            );
    }
}
