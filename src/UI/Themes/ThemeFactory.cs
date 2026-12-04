using ConCon.Core;

namespace ConCon.UI.Themes
{
    internal static class ThemeFactory
    {
        private static readonly IWidgetTheme ClassicInstance = new ClassicTheme();
        private static readonly IWidgetTheme PixelInstance = new PixelTheme();

        public static IWidgetTheme GetTheme(ThemeMode mode)
        {
            if (mode == ThemeMode.Classic)
            {
                return ClassicInstance;
            }
            return PixelInstance;
        }
    }
}
