using System;
using Avalonia.Media;

namespace Comparo.UI.Common.Highlighting
{
    public interface ITheme
    {
        Color Key { get; }
        Color String { get; }
        Color Number { get; }
        Color Boolean { get; }
        Color Tag { get; }
        Color Attribute { get; }
        Color Content { get; }
    }

    public class ThemeManager
    {
        public enum ThemeMode
        {
            Light,
            Dark
        }

        public static readonly ITheme LightTheme = new LightThemeImpl();
        public static readonly ITheme DarkTheme = new DarkThemeImpl();

        private static ThemeMode _currentTheme = ThemeMode.Dark;

        public static ThemeMode CurrentTheme
        {
            get => _currentTheme;
            private set
            {
                _currentTheme = value;
                ThemeChanged?.Invoke(null, EventArgs.Empty);
            }
        }

        public static event EventHandler? ThemeChanged;

        public static ITheme GetTheme() => CurrentTheme == ThemeMode.Dark ? DarkTheme : LightTheme;

        public static void SetTheme(ThemeMode theme) => CurrentTheme = theme;

        public static void ToggleTheme() => CurrentTheme = CurrentTheme == ThemeMode.Dark ? ThemeMode.Light : ThemeMode.Dark;

        private class LightThemeImpl : ITheme
        {
            public Color Key => Color.FromRgb(0, 0, 139);
            public Color String => Color.FromRgb(0, 128, 0);
            public Color Number => Color.FromRgb(139, 0, 0);
            public Color Boolean => Color.FromRgb(128, 0, 128);
            public Color Tag => Color.FromRgb(0, 0, 255);
            public Color Attribute => Color.FromRgb(0, 100, 0);
            public Color Content => Color.FromRgb(0, 0, 0);
        }

        private class DarkThemeImpl : ITheme
        {
            public Color Key => Color.FromRgb(156, 220, 254);
            public Color String => Color.FromRgb(206, 145, 120);
            public Color Number => Color.FromRgb(181, 206, 168);
            public Color Boolean => Color.FromRgb(209, 154, 102);
            public Color Tag => Color.FromRgb(86, 182, 194);
            public Color Attribute => Color.FromRgb(207, 207, 194);
            public Color Content => Color.FromRgb(171, 178, 191);
        }
    }
}
