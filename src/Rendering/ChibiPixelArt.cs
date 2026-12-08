using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ConCon.Rendering
{
    internal sealed class ChibiPalette
    {
        public Color Background;
        public Color HeaderBg;
        public Color OuterBorder;
        public Color InnerBorder;
        public Color HoverFill;
        public Color HoverBorder;
        public Color Text;
        public Color MutedText;
        public Color AccentPink;
        public Color UpRed;
        public Color DownGreen;
        public Color DotSeparator;
        public Color MascotOutline;
        public Color MascotFace;
        public Color MascotEarPink;
        public Color MascotEye;
        public Color MascotHighlight;

        public static ChibiPalette ForTheme(bool isLight)
        {
            ChibiPalette p = new ChibiPalette();
            if (isLight)
            {
                p.Background = Color.FromArgb(0xFF, 0xF8, 0xF2);
                p.HeaderBg = Color.FromArgb(0xFF, 0xEF, 0xF5);
                p.OuterBorder = Color.FromArgb(0x4A, 0x3B, 0x47);
                p.InnerBorder = Color.FromArgb(0xF2, 0xC6, 0xD8);
                p.HoverFill = Color.FromArgb(0xFF, 0xDC, 0xE9);
                p.HoverBorder = Color.FromArgb(0xE6, 0x6B, 0x92);
                p.Text = Color.FromArgb(0x3B, 0x2E, 0x38);
                p.MutedText = Color.FromArgb(0x8C, 0x7A, 0x86);
                p.AccentPink = Color.FromArgb(0xEC, 0x5B, 0x87);
                p.UpRed = Color.FromArgb(0xD9, 0x2B, 0x3A);
                p.DownGreen = Color.FromArgb(0x16, 0xA3, 0x4A);
                p.DotSeparator = Color.FromArgb(0xE5, 0xBE, 0xD0);
                p.MascotOutline = Color.FromArgb(0x4A, 0x3B, 0x47);
                p.MascotFace = Color.FromArgb(0xFF, 0xFF, 0xFE);
                p.MascotEarPink = Color.FromArgb(0xFF, 0x9E, 0xBB);
                p.MascotEye = Color.FromArgb(0x3B, 0x2E, 0x38);
                p.MascotHighlight = Color.FromArgb(0xFF, 0xFF, 0xFF);
            }
            else
            {
                p.Background = Color.FromArgb(0x22, 0x1E, 0x2E);
                p.HeaderBg = Color.FromArgb(0x2C, 0x26, 0x3D);
                p.OuterBorder = Color.FromArgb(0x12, 0x0F, 0x1A);
                p.InnerBorder = Color.FromArgb(0x48, 0x3E, 0x63);
                p.HoverFill = Color.FromArgb(0x3A, 0x31, 0x52);
                p.HoverBorder = Color.FromArgb(0xFF, 0x9E, 0xBB);
                p.Text = Color.FromArgb(0xFF, 0xF4, 0xEC);
                p.MutedText = Color.FromArgb(0xA6, 0x9B, 0xB8);
                p.AccentPink = Color.FromArgb(0xFF, 0x7A, 0xA2);
                p.UpRed = Color.FromArgb(0xFF, 0x5C, 0x6C);
                p.DownGreen = Color.FromArgb(0x4A, 0xDE, 0x80);
                p.DotSeparator = Color.FromArgb(0x52, 0x46, 0x6E);
                p.MascotOutline = Color.FromArgb(0x15, 0x11, 0x20);
                p.MascotFace = Color.FromArgb(0xFF, 0xF8, 0xF0);
                p.MascotEarPink = Color.FromArgb(0xFF, 0x8F, 0xB3);
                p.MascotEye = Color.FromArgb(0x24, 0x1E, 0x30);
                p.MascotHighlight = Color.FromArgb(0xFF, 0xFF, 0xFF);
            }
            return p;
        }
    }

    internal static class ChibiPixelArt
    {
        // rave was here. 16x12 chibi ears and blush.
        private static readonly string[] MascotRows = new string[]
        {
            "..OO........OO..",
            ".OWWO......OWWO.",
            ".OWPWO....OWPWO.",
            ".OWPWOOOOOOWPWO.",
            ".OWWWWWWWWWWWWO.",
            "OWWWWWWWWWWWWWWO",
            "OWWWHEWWWWHEWWWO",
            "OWWWEEWWWWEEWWWO",
            "OWPPWWWMMWWWPPWO",
            "OWWWWWWWWWWWWWWO",
            ".OWWWWWWWWWWWWO.",
            "..OOOOOOOOOOOO.."
        };

        private static readonly string[] HeartRows = new string[]
        {
            ".FF.FF.",
            "FHFFFFF",
            "FFFFFFF",
            ".FFFFF.",
            "..FFF..",
            "...F..."
        };

        private static readonly string[] GemFilledRows = new string[]
        {
            "..F..",
            ".FFF.",
            "FFFFF",
            ".FFF.",
            "..F.."
        };

        private static readonly string[] GemHollowRows = new string[]
        {
            "..F..",
            ".F.F.",
            "F...F",
            ".F.F.",
            "..F.."
        };

        private static readonly string[] CrossRows = new string[]
        {
            "F...F",
            ".F.F.",
            "..F..",
            ".F.F.",
            "F...F"
        };

        private static readonly string[] UpArrowRows = new string[]
        {
            "..F..",
            ".FFF.",
            "FFFFF",
            "..F..",
            "..F..",
            "..F..",
            "..F.."
        };

        private static readonly string[] DownArrowRows = new string[]
        {
            "..F..",
            "..F..",
            "..F..",
            "..F..",
            "FFFFF",
            ".FFF.",
            "..F.."
        };

        public static int MascotWidth(int px)
        {
            return 16 * px;
        }

        public static int MascotHeight(int px)
        {
            return 12 * px;
        }

        public static void DrawMascot(Graphics g, int x, int y, int px, ChibiPalette palette)
        {
            SmoothingMode prevSmooth = g.SmoothingMode;
            PixelOffsetMode prevOffset = g.PixelOffsetMode;
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.None;

            try
            {
                using (SolidBrush outlineBrush = new SolidBrush(palette.MascotOutline))
                using (SolidBrush faceBrush = new SolidBrush(palette.MascotFace))
                using (SolidBrush pinkBrush = new SolidBrush(palette.MascotEarPink))
                using (SolidBrush eyeBrush = new SolidBrush(palette.MascotEye))
                using (SolidBrush hiBrush = new SolidBrush(palette.MascotHighlight))
                {
                    for (int r = 0; r < MascotRows.Length; r++)
                    {
                        string row = MascotRows[r];
                        for (int c = 0; c < row.Length; c++)
                        {
                            char ch = row[c];
                            Brush brush = null;
                            if (ch == 'O' || ch == 'M')
                            {
                                brush = outlineBrush;
                            }
                            else if (ch == 'W')
                            {
                                brush = faceBrush;
                            }
                            else if (ch == 'P')
                            {
                                brush = pinkBrush;
                            }
                            else if (ch == 'E')
                            {
                                brush = eyeBrush;
                            }
                            else if (ch == 'H')
                            {
                                brush = hiBrush;
                            }

                            if (brush != null)
                            {
                                g.FillRectangle(brush, x + c * px, y + r * px, px, px);
                            }
                        }
                    }
                }
            }
            finally
            {
                g.SmoothingMode = prevSmooth;
                g.PixelOffsetMode = prevOffset;
            }
        }

        public static void DrawHeart(Graphics g, int x, int y, int px, Color fill, Color highlight)
        {
            DrawTwoToneGrid(g, x, y, px, HeartRows, fill, highlight);
        }

        public static void DrawStatusGem(Graphics g, int x, int y, int px, Color fill, bool hollow)
        {
            DrawTwoToneGrid(g, x, y, px, hollow ? GemHollowRows : GemFilledRows, fill, fill);
        }

        public static void DrawExitCross(Graphics g, int x, int y, int px, Color color)
        {
            DrawTwoToneGrid(g, x, y, px, CrossRows, color, color);
        }

        public static void DrawTinyUpDownArrows(Graphics g, int x, int y, int px, Color upRed, Color downGreen)
        {
            DrawTwoToneGrid(g, x, y, px, UpArrowRows, upRed, upRed);
            DrawTwoToneGrid(g, x + 6 * px, y, px, DownArrowRows, downGreen, downGreen);
        }

        public static void DrawArrow(Graphics g, bool up, int x, int y, int px, Color color, Color shadowColor)
        {
            string[] rows = up ? UpArrowRows : DownArrowRows;
            int shadowOffset = Math.Max(1, px / 2);
            DrawTwoToneGrid(g, x + shadowOffset, y + shadowOffset, px, rows, shadowColor, shadowColor);
            DrawTwoToneGrid(g, x, y, px, rows, color, color);
        }

        public static Region CreateSteppedRegion(int width, int height, int step)
        {
            if (width <= step * 2 || height <= step * 2 || step <= 0)
            {
                return new Region(new Rectangle(0, 0, Math.Max(1, width), Math.Max(1, height)));
            }

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddPolygon(new Point[]
                {
                    new Point(step, 0),
                    new Point(width - step, 0),
                    new Point(width - step, step),
                    new Point(width, step),
                    new Point(width, height - step),
                    new Point(width - step, height - step),
                    new Point(width - step, height),
                    new Point(step, height),
                    new Point(step, height - step),
                    new Point(0, height - step),
                    new Point(0, step),
                    new Point(step, step)
                });
                return new Region(path);
            }
        }

        private static void DrawTwoToneGrid(Graphics g, int x, int y, int px, string[] rows, Color fill, Color highlight)
        {
            SmoothingMode prevSmooth = g.SmoothingMode;
            PixelOffsetMode prevOffset = g.PixelOffsetMode;
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.None;

            try
            {
                using (SolidBrush fillBrush = new SolidBrush(fill))
                using (SolidBrush hiBrush = new SolidBrush(highlight))
                {
                    for (int r = 0; r < rows.Length; r++)
                    {
                        string row = rows[r];
                        for (int c = 0; c < row.Length; c++)
                        {
                            char ch = row[c];
                            if (ch == 'F')
                            {
                                g.FillRectangle(fillBrush, x + c * px, y + r * px, px, px);
                            }
                            else if (ch == 'H')
                            {
                                g.FillRectangle(hiBrush, x + c * px, y + r * px, px, px);
                            }
                        }
                    }
                }
            }
            finally
            {
                g.SmoothingMode = prevSmooth;
                g.PixelOffsetMode = prevOffset;
            }
        }
    }
}
