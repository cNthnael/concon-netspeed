using System;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace ConCon.Rendering
{
    internal static class EmbeddedFonts
    {
        private const string PixelFontResource = "ConCon.Assets.VT323-Regular.ttf";
        private const string ClassicFontResource = "ConCon.Assets.IBMPlexMono-Regular.ttf";

        private static readonly PrivateFontCollection PixelCollection = new PrivateFontCollection();
        private static readonly PrivateFontCollection ClassicCollection = new PrivateFontCollection();

        private static readonly FontFamily _pixelFamily = LoadFamily(PixelCollection, PixelFontResource);
        private static readonly FontFamily _classicFamily = LoadFamily(ClassicCollection, ClassicFontResource);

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

        private static FontFamily LoadFamily(PrivateFontCollection collection, string resourceName)
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream stream = asm.GetManifestResourceStream(resourceName))
                {
                    if (stream == null)
                    {
                        return null;
                    }

                    byte[] data = new byte[stream.Length];
                    int offset = 0;
                    while (offset < data.Length)
                    {
                        int read = stream.Read(data, offset, data.Length - offset);
                        if (read <= 0)
                        {
                            break;
                        }
                        offset += read;
                    }

                    if (offset <= 0)
                    {
                        return null;
                    }

                    // Keep native buffer alive for the lifetime of the static PrivateFontCollection.
                    IntPtr ptr = Marshal.AllocCoTaskMem(offset);
                    Marshal.Copy(data, 0, ptr, offset);
                    collection.AddMemoryFont(ptr, offset);

                    if (collection.Families.Length > 0)
                    {
                        return collection.Families[0];
                    }
                }
            }
            catch
            {
            }

            return null;
        }
    }
}
