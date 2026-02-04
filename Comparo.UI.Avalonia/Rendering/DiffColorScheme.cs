using Avalonia.Media;

namespace Comparo.UI.Common.Rendering
{
    public interface IDiffColorScheme
    {
        Color Added { get; }
        Color Removed { get; }
        Color Modified { get; }
        Color Reordered { get; }
    }

    public static class DiffColorScheme
    {
        public static readonly IDiffColorScheme LightTheme = new LightDiffColorScheme();
        public static readonly IDiffColorScheme DarkTheme = new DarkDiffColorScheme();

        private class LightDiffColorScheme : IDiffColorScheme
        {
            public Color Added => Color.FromArgb(200, 200, 255, 200);
            public Color Removed => Color.FromArgb(200, 255, 200, 200);
            public Color Modified => Color.FromArgb(200, 255, 255, 200);
            public Color Reordered => Color.FromArgb(200, 255, 220, 180);
        }

        private class DarkDiffColorScheme : IDiffColorScheme
        {
            public Color Added => Color.FromArgb(200, 50, 150, 50);
            public Color Removed => Color.FromArgb(200, 150, 50, 50);
            public Color Modified => Color.FromArgb(200, 150, 150, 50);
            public Color Reordered => Color.FromArgb(200, 150, 100, 30);
        }
    }
}
