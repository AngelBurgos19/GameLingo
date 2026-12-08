
using System;
using System.Text;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace GameLingo.Services
{
    public static class CTCDecoder
    {
        public static string Decode(
            Tensor<float> output,
            string[] characters)
        {
            int timeSteps = output.Dimensions[1];
            int classCount = output.Dimensions[2];

            if (classCount != characters.Length + 2)
            {
                throw new InvalidOperationException(
                    "Character dictionary size mismatch."
                );
            }

            var result = new StringBuilder();

            int previousIndex = -1;

            for (int t = 0; t < timeSteps; t++)
            {
                int bestIndex = 0;
                float bestScore = float.NegativeInfinity;

                for (int c = 0; c < classCount; c++)
                {
                    float score = output[0, t, c];

                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestIndex = c;
                    }
                }

                if (bestIndex != 0 &&
                    bestIndex != previousIndex)
                {
                    int characterIndex = bestIndex - 1;

                    if (characterIndex < characters.Length)
                    {
                        result.Append(
                            characters[characterIndex]
                        );
                    }
                    else if (
                        characterIndex == characters.Length)
                    {
                        result.Append(' ');
                    }
                }

                previousIndex = bestIndex;
            }

            return result.ToString();
        }
    }
}
