using System.Drawing;

namespace GameLingo.Services
{
    public static class TextOrientationService
    {
        private const double VerticalThreshold = 1.5;

        public static bool IsVertical(Bitmap bitmap)
        {
            double ratio =
                (double)bitmap.Height / bitmap.Width;

            return ratio >= VerticalThreshold;
        }
    }
}