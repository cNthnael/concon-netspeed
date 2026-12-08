using System;
using System.Drawing;
using System.Drawing.Text;
using System.IO;

namespace ConCon.Rendering
{
    internal static class EmbeddedFonts
    {
        private const string PixelFontRelativePath = @"assets\fonts\DotGothic16-Regular.ttf";
        private const string ClassicFontRelativePath = @"assets\fonts\IBMPlexMono-Regular.ttf";

        private static readonly PrivateFontCollection PixelCollection = new PrivateFontCollection();
        private static readonly PrivateFontCollection ClassicCollection = new PrivateFontCollection();

        private static readonly FontFamily _pixelFamily = LoadFamily(PixelCollection, PixelFontRelativePath);
        private static readonly FontFamily _classicFamily = LoadFamily(ClassicCollection, ClassicFontRelativePath);

        public static bool IsCustomPixelFontLoaded
        {
            get { return _pixelFamily != null; }
        }

        public static bool IsCustomClassicFontLoaded
        {
            get { return _classicFamily != null; }
        }

        public static string PixelFamilyName
        {
            get { return _pixelFamily != null ? _pixelFamily.Name : "Consolas"; }
        }

        public static string ClassicFamilyName
        {
            get { return _classicFamily != null ? _classicFamily.Name : "Segoe UI"; }
        }

        public static Font CreatePixelFont(float sizePx, FontStyle style)
        {
            FontFamily fam = _pixelFamily != null ? _pixelFamily : FontFamily.GenericMonospace;
            FontStyle resolved = fam.IsStyleAvailable(style) ? style : FontStyle.Regular;
            return new Font(fam, Math.Max(6.0f, sizePx), resolved, GraphicsUnit.Pixel);
        }

        public static Font CreateClassicFont(float sizePx, FontStyle style)
        {
            FontFamily fam = _classicFamily != null ? _classicFamily : FontFamily.GenericSansSerif;
            FontStyle resolved = fam.IsStyleAvailable(style) ? style : FontStyle.Regular;
            return new Font(fam, Math.Max(6.0f, sizePx), resolved, GraphicsUnit.Pixel);
        }

        private static FontFamily LoadFamily(PrivateFontCollection collection, string relativePath)
        {
            try
            {
                string fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativePath);
                if (!File.Exists(fullPath))
                {
                    return null;
                }

                collection.AddFontFile(fullPath);
                if (collection.Families.Length > 0)
                {
                    // rave was here.
                    return collection.Families[0];
                }
            }
            catch
            {
            }

            return null;
        }
    }
}
