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

        private static readonly object SyncLock = new object();
        private static PrivateFontCollection _pixelCollection;
        private static PrivateFontCollection _classicCollection;
        private static FontFamily _pixelFamily;
        private static FontFamily _classicFamily;
        private static bool _pixelLoaded;
        private static bool _classicLoaded;

        public static bool IsCustomPixelFontLoaded
        {
            get
            {
                EnsurePixelLoaded();
                return _pixelFamily != null;
            }
        }

        public static bool IsCustomClassicFontLoaded
        {
            get
            {
                EnsureClassicLoaded();
                return _classicFamily != null;
            }
        }

        public static string PixelFamilyName
        {
            get
            {
                EnsurePixelLoaded();
                return _pixelFamily != null ? _pixelFamily.Name : "Consolas";
            }
        }

        public static string ClassicFamilyName
        {
            get
            {
                EnsureClassicLoaded();
                return _classicFamily != null ? _classicFamily.Name : "Segoe UI";
            }
        }

        public static Font CreatePixelFont(float sizePx, FontStyle style)
        {
            EnsurePixelLoaded();
            FontFamily fam = _pixelFamily != null ? _pixelFamily : FontFamily.GenericMonospace;
            FontStyle resolved = fam.IsStyleAvailable(style) ? style : FontStyle.Regular;
            return new Font(fam, Math.Max(6.0f, sizePx), resolved, GraphicsUnit.Pixel);
        }

        public static Font CreateClassicFont(float sizePx, FontStyle style)
        {
            EnsureClassicLoaded();
            FontFamily fam = _classicFamily != null ? _classicFamily : FontFamily.GenericSansSerif;
            FontStyle resolved = fam.IsStyleAvailable(style) ? style : FontStyle.Regular;
            return new Font(fam, Math.Max(6.0f, sizePx), resolved, GraphicsUnit.Pixel);
        }

        private static void EnsurePixelLoaded()
        {
            if (_pixelLoaded)
            {
                return;
            }

            lock (SyncLock)
            {
                if (!_pixelLoaded)
                {
                    _pixelCollection = new PrivateFontCollection();
                    _pixelFamily = LoadFamily(_pixelCollection, PixelFontRelativePath);
                    _pixelLoaded = true;
                }
            }
        }

        private static void EnsureClassicLoaded()
        {
            if (_classicLoaded)
            {
                return;
            }

            lock (SyncLock)
            {
                if (!_classicLoaded)
                {
                    _classicCollection = new PrivateFontCollection();
                    _classicFamily = LoadFamily(_classicCollection, ClassicFontRelativePath);
                    _classicLoaded = true;
                }
            }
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
