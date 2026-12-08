using System.Windows;

namespace GameLingo.Models
{
    public class TextBlockRegion
    {
        public Rect Bounds { get; set; }

        public string Text { get; set; } = string.Empty;

        public double Confidence { get; set; }
    }
}