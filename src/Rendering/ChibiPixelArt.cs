using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using ConCon.Core;

namespace ConCon.Rendering
{
    internal struct MascotPose
    {
        public MascotSpecies Species;
        public int EyeOffsetX;
        public int EyeOffsetY;
        public bool Blink;
        public bool HappySquint;
        public bool MeowOpen;
        public int TongueLevel;
        public int LeftEarShift;
        public int RightEarShift;
        public int HeadBobY;
        public bool ShowHeart;

        public static MascotPose Neutral
        {
            get { return new MascotPose(); }
        }

        public bool SameAs(MascotPose other)
        {
            return Species == other.Species &&
                   EyeOffsetX == other.EyeOffsetX &&
                   EyeOffsetY == other.EyeOffsetY &&
                   Blink == other.Blink &&
                   HappySquint == other.HappySquint &&
                   MeowOpen == other.MeowOpen &&
                   TongueLevel == other.TongueLevel &&
                   LeftEarShift == other.LeftEarShift &&
                   RightEarShift == other.RightEarShift &&
                   HeadBobY == other.HeadBobY &&
                   ShowHeart == other.ShowHeart;
        }

        public static MascotPose ComputeAlivePose(
            int elapsedMs,
            int vocalRemainingMs,
            Point mascotScreenCenter,
            Point cursorScreenPos)
        {
            return ComputeAlivePose(elapsedMs, vocalRemainingMs, mascotScreenCenter, cursorScreenPos, MascotSpecies.Dog);
        }

        public static MascotPose ComputeAlivePose(
            int elapsedMs,
            int vocalRemainingMs,
            Point mascotScreenCenter,
            Point cursorScreenPos,
            MascotSpecies species)
        {
            MascotPose pose = new MascotPose();
            pose.Species = species;

            int dx = cursorScreenPos.X - mascotScreenCenter.X;
            int dy = cursorScreenPos.Y - mascotScreenCenter.Y;
            if (dx < -24)
            {
                pose.EyeOffsetX = -1;
            }
            else if (dx > 24)
            {
                pose.EyeOffsetX = 1;
            }

            if (dy < -24)
            {
                pose.EyeOffsetY = -1;
            }
            else if (dy > 24)
            {
                pose.EyeOffsetY = 1;
            }

            if (species == MascotSpecies.Cat)
            {
                pose.TongueLevel = 0;
                pose.HeadBobY = 0;

                if (vocalRemainingMs > 0)
                {
                    pose.MeowOpen = ((vocalRemainingMs / 170) % 2 == 0);
                    pose.HappySquint = true;
                    pose.LeftEarShift = -1;
                    pose.RightEarShift = -1;
                    pose.ShowHeart = true;
                    pose.Blink = false;
                    return pose;
                }

                int catBlinkPhase = elapsedMs % 4200;
                pose.Blink = (catBlinkPhase >= 3850 && catBlinkPhase < 4110);

                if ((elapsedMs % 3100) < 160)
                {
                    pose.LeftEarShift = 1;
                }
                if (((elapsedMs + 1400) % 3700) < 160)
                {
                    pose.RightEarShift = 1;
                }

                pose.ShowHeart = (elapsedMs < 1500);
                return pose;
            }

            if (vocalRemainingMs > 0)
            {
                pose.HeadBobY = ((vocalRemainingMs / 160) % 2 == 0) ? -1 : 0;
                pose.TongueLevel = 2;
                pose.LeftEarShift = -1;
                pose.RightEarShift = -1;
                pose.ShowHeart = true;
                pose.Blink = false;
                return pose;
            }

            int blinkPhase = elapsedMs % 3200;
            pose.Blink = (blinkPhase >= 2950 && blinkPhase < 3100);
            pose.TongueLevel = ((elapsedMs / 220) % 2 == 0) ? 2 : 1;

            int leftCycle = elapsedMs % 1900;
            int leftPerkCycle = elapsedMs % 4100;
            if (leftCycle < 200)
            {
                pose.LeftEarShift = 1;
            }
            else if (leftPerkCycle >= 3850)
            {
                pose.LeftEarShift = -1;
            }

            int rightCycle = (elapsedMs + 700) % 2300;
            int rightPerkCycle = (elapsedMs + 1100) % 4700;
            if (rightCycle < 200)
            {
                pose.RightEarShift = 1;
            }
            else if (rightPerkCycle >= 4450)
            {
                pose.RightEarShift = -1;
            }

            pose.ShowHeart = (elapsedMs < 1500);
            return pose;
        }
    }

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
            DrawMascot(g, x, y, px, palette, MascotPose.Neutral);
        }

        public static void DrawMascot(Graphics g, int x, int y, int px, ChibiPalette palette, MascotPose pose)
        {
            SmoothingMode prevSmooth = g.SmoothingMode;
            PixelOffsetMode prevOffset = g.PixelOffsetMode;
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.None;

            int bobY = y + Clamp(pose.HeadBobY, -1, 1) * px;

            try
            {
                using (SolidBrush outlineBrush = new SolidBrush(palette.MascotOutline))
                using (SolidBrush faceBrush = new SolidBrush(palette.MascotFace))
                using (SolidBrush pinkBrush = new SolidBrush(palette.MascotEarPink))
                using (SolidBrush eyeBrush = new SolidBrush(palette.MascotEye))
                using (SolidBrush hiBrush = new SolidBrush(palette.MascotHighlight))
                using (SolidBrush tongueBrush = new SolidBrush(palette.AccentPink))
                {
                    // Draw ears (rows 0..2) with independent perk/flick offsets
                    DrawEarSection(g, x, bobY, px, 0, 5, Clamp(pose.LeftEarShift, -1, 1), -1, outlineBrush, faceBrush, pinkBrush);
                    DrawEarSection(g, x, bobY, px, 10, 15, Clamp(pose.RightEarShift, -1, 1), 1, outlineBrush, faceBrush, pinkBrush);

                    // Draw head base (rows 3..11), replacing default static E/H cells with W for dynamic eyes
                    for (int r = 3; r < MascotRows.Length; r++)
                    {
                        string row = MascotRows[r];
                        for (int c = 0; c < row.Length; c++)
                        {
                            char ch = row[c];
                            if (ch == 'E' || ch == 'H')
                            {
                                ch = 'W';
                            }

                            Brush brush = ResolveMascotBrush(ch, outlineBrush, faceBrush, pinkBrush);
                            if (brush != null)
                            {
                                g.FillRectangle(brush, x + c * px, bobY + r * px, px, px);
                            }
                        }
                    }

                    // Dynamic eyes following cursor or blinking
                    int eyeRow = 6 + Clamp(pose.EyeOffsetY, -1, 1);
                    int leftCol = 4 + Clamp(pose.EyeOffsetX, -1, 1);
                    int rightCol = 10 + Clamp(pose.EyeOffsetX, -1, 1);
                    if (eyeRow >= 7 && leftCol < 4)
                    {
                        leftCol = 4;
                    }
                    if (eyeRow >= 7 && rightCol > 10)
                    {
                        rightCol = 10;
                    }

                    if (pose.HappySquint)
                    {
                        g.FillRectangle(eyeBrush, x + leftCol * px, bobY + eyeRow * px, 2 * px, px);
                        g.FillRectangle(eyeBrush, x + rightCol * px, bobY + eyeRow * px, 2 * px, px);
                    }
                    else if (pose.Blink)
                    {
                        g.FillRectangle(eyeBrush, x + leftCol * px, bobY + (eyeRow + 1) * px, 2 * px, px);
                        g.FillRectangle(eyeBrush, x + rightCol * px, bobY + (eyeRow + 1) * px, 2 * px, px);
                    }
                    else
                    {
                        g.FillRectangle(eyeBrush, x + leftCol * px, bobY + eyeRow * px, 2 * px, 2 * px);
                        g.FillRectangle(eyeBrush, x + rightCol * px, bobY + eyeRow * px, 2 * px, 2 * px);

                        int hiOffset = (pose.EyeOffsetX > 0) ? 1 : 0;
                        g.FillRectangle(hiBrush, x + (leftCol + hiOffset) * px, bobY + eyeRow * px, px, px);
                        g.FillRectangle(hiBrush, x + (rightCol + hiOffset) * px, bobY + eyeRow * px, px, px);
                    }

                    // Species-specific mouth & cheeks
                    if (pose.Species == MascotSpecies.Cat)
                    {
                        if (pose.MeowOpen)
                        {
                            g.FillRectangle(outlineBrush, x + 7 * px, bobY + 8 * px, 2 * px, px);
                            g.FillRectangle(tongueBrush, x + 7 * px, bobY + 9 * px, 2 * px, px);
                        }
                        else
                        {
                            g.FillRectangle(outlineBrush, x + 7 * px, bobY + 8 * px, 2 * px, px);
                            g.FillRectangle(outlineBrush, x + 6 * px, bobY + 9 * px, px, px);
                            g.FillRectangle(outlineBrush, x + 9 * px, bobY + 9 * px, px, px);
                        }

                        if (x >= px)
                        {
                            g.FillRectangle(outlineBrush, x - px, bobY + 7 * px, px, px);
                            g.FillRectangle(outlineBrush, x - px, bobY + 9 * px, px, px);
                            g.FillRectangle(outlineBrush, x + 16 * px, bobY + 7 * px, px, px);
                            g.FillRectangle(outlineBrush, x + 16 * px, bobY + 9 * px, px, px);
                        }
                    }
                    else
                    {
                        // Panting dog tongue (level 1..2)
                        int tongue = Clamp(pose.TongueLevel, 0, 2);
                        if (tongue >= 1)
                        {
                            g.FillRectangle(outlineBrush, x + 7 * px, bobY + 8 * px, 2 * px, px);
                            g.FillRectangle(tongueBrush, x + 7 * px, bobY + 9 * px, 2 * px, px);
                            g.FillRectangle(pinkBrush, x + 7 * px, bobY + 9 * px, px, px);
                        }
                        if (tongue >= 2)
                        {
                            g.FillRectangle(tongueBrush, x + 7 * px, bobY + 10 * px, 2 * px, px);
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

        private static void DrawEarSection(
            Graphics g,
            int x,
            int y,
            int px,
            int colStart,
            int colEnd,
            int shift,
            int outwardSign,
            Brush outlineBrush,
            Brush faceBrush,
            Brush pinkBrush)
        {
            if (shift == -1)
            {
                for (int r = 0; r <= 2; r++)
                {
                    DrawEarRowSlice(g, x, y, px, MascotRows[r], r - 1, colStart, colEnd, 0, outlineBrush, faceBrush, pinkBrush);
                }
                DrawEarRowSlice(g, x, y, px, MascotRows[2], 2, colStart, colEnd, 0, outlineBrush, faceBrush, pinkBrush);
            }
            else if (shift == 1)
            {
                for (int r = 0; r <= 1; r++)
                {
                    DrawEarRowSlice(g, x, y, px, MascotRows[r], r, colStart, colEnd, outwardSign, outlineBrush, faceBrush, pinkBrush);
                }
                DrawEarRowSlice(g, x, y, px, MascotRows[2], 2, colStart, colEnd, 0, outlineBrush, faceBrush, pinkBrush);
            }
            else
            {
                for (int r = 0; r <= 2; r++)
                {
                    DrawEarRowSlice(g, x, y, px, MascotRows[r], r, colStart, colEnd, 0, outlineBrush, faceBrush, pinkBrush);
                }
            }
        }

        private static void DrawEarRowSlice(
            Graphics g,
            int x,
            int y,
            int px,
            string row,
            int targetRow,
            int colStart,
            int colEnd,
            int colOffset,
            Brush outlineBrush,
            Brush faceBrush,
            Brush pinkBrush)
        {
            for (int c = colStart; c <= colEnd; c++)
            {
                Brush brush = ResolveMascotBrush(row[c], outlineBrush, faceBrush, pinkBrush);
                if (brush != null)
                {
                    g.FillRectangle(brush, x + (c + colOffset) * px, y + targetRow * px, px, px);
                }
            }
        }

        private static Brush ResolveMascotBrush(char ch, Brush outlineBrush, Brush faceBrush, Brush pinkBrush)
        {
            if (ch == 'O' || ch == 'M')
            {
                return outlineBrush;
            }
            if (ch == 'W')
            {
                return faceBrush;
            }
            if (ch == 'P')
            {
                return pinkBrush;
            }
            return null;
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min)
            {
                return min;
            }
            if (value > max)
            {
                return max;
            }
            return value;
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
