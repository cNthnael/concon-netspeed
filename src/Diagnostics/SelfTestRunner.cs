using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using ConCon.Core;
using ConCon.Platform;
using ConCon.Rendering;
using ConCon.UI;
using ConCon.UI.Controls;
using ConCon.UI.Themes;

namespace ConCon.Diagnostics
{
    internal static class SelfTestRunner
    {
        public static int Run(string logPath)
        {
            List<string> lines = new List<string>();
            bool allPassed = true;

            allPassed &= Check("FormatSpeed Fixed Units", delegate
            {
                AssertEqual("0.0 KB/s", NetworkMonitor.FormatSpeed(0, SpeedUnit.KBps));
                AssertEqual("0.5 KB/s", NetworkMonitor.FormatSpeed(512, SpeedUnit.KBps));
                AssertEqual("5120 KB/s", NetworkMonitor.FormatSpeed(1024.0 * 1024.0 * 5.0, SpeedUnit.KBps));

                AssertEqual("0.00 MB/s", NetworkMonitor.FormatSpeed(0, SpeedUnit.MBps));
                AssertEqual("0.50 MB/s", NetworkMonitor.FormatSpeed(512.0 * 1024.0, SpeedUnit.MBps));
                AssertEqual("125.4 MB/s", NetworkMonitor.FormatSpeed(1024.0 * 1024.0 * 125.4, SpeedUnit.MBps));

                AssertEqual("0.0 Kbps", NetworkMonitor.FormatSpeed(0, SpeedUnit.Kbps));
                AssertEqual("1.0 Kbps", NetworkMonitor.FormatSpeed(125, SpeedUnit.Kbps));
                AssertEqual("10000 Kbps", NetworkMonitor.FormatSpeed(125000.0 * 10.0, SpeedUnit.Kbps));

                AssertEqual("0.00 Mbps", NetworkMonitor.FormatSpeed(0, SpeedUnit.Mbps));
                AssertEqual("0.10 Mbps", NetworkMonitor.FormatSpeed(12500, SpeedUnit.Mbps));
                AssertEqual("150.0 Mbps", NetworkMonitor.FormatSpeed(125000.0 * 150.0, SpeedUnit.Mbps));

                AssertEqual("0 B", NetworkMonitor.FormatBytes(0));
                AssertEqual("512 B", NetworkMonitor.FormatBytes(512));
                AssertEqual("1.5 KB", NetworkMonitor.FormatBytes(1536));
                AssertEqual("2.0 MB", NetworkMonitor.FormatBytes(2L * 1024L * 1024L));
                AssertEqual("1.50 GB", NetworkMonitor.FormatBytes((1024L * 1024L * 1024L * 3L) / 2L));
            }, lines);

            List<AdapterInfo> adapters = null;
            allPassed &= Check("GetVisibleAdapters", delegate
            {
                adapters = NetworkMonitor.GetVisibleAdapters();
                if (adapters == null || adapters.Count == 0)
                {
                    throw new InvalidOperationException("No visible adapters returned.");
                }

                for (int i = 0; i < adapters.Count; i++)
                {
                    AdapterInfo a = adapters[i];
                    if (a.InterfaceType == NetworkInterfaceType.Loopback)
                    {
                        throw new InvalidOperationException("Loopback leaked into visible adapters: " + a.Name);
                    }
                    if (!string.IsNullOrEmpty(a.Description) &&
                        a.Description.IndexOf("Wi-Fi Direct Virtual Adapter", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        throw new InvalidOperationException("Hidden virtual adapter leaked: " + a.Name);
                    }
                    lines.Add(string.Format("  Adapter: {0} [{1}] ({2}) Id={3}",
                        a.Name,
                        a.IsUp ? "Up" : "Down",
                        a.Description,
                        a.Id));
                }
            }, lines);

            allPassed &= Check("Sample & Adapter Switch", delegate
            {
                lines.Add(string.Format("  Runtime arch: {0}", IntPtr.Size == 4 ? "x86" : "x64"));

                NetworkMonitor monitor = new NetworkMonitor();
                monitor.Sample(AppConfig.AutoAdapterId);
                Thread.Sleep(250);
                SpeedSample s2 = monitor.Sample(AppConfig.AutoAdapterId);
                Thread.Sleep(150);
                SpeedSample s3Fast = monitor.Sample(AppConfig.AutoAdapterId);

                if (s2.UploadBytesPerSec < 0 || s2.DownloadBytesPerSec < 0 ||
                    s3Fast.UploadBytesPerSec < 0 || s3Fast.DownloadBytesPerSec < 0)
                {
                    throw new InvalidOperationException("Negative speed reported.");
                }

                lines.Add(string.Format("  Auto sample: {0} connected={1} up={2} down={3}",
                    s2.AdapterName,
                    s2.IsConnected,
                    NetworkMonitor.FormatSpeed(s2.UploadBytesPerSec, SpeedUnit.KBps),
                    NetworkMonitor.FormatSpeed(s2.DownloadBytesPerSec, SpeedUnit.KBps)));

                if (s2.IsConnected && !string.IsNullOrEmpty(s2.AdapterId))
                {
                    NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                    for (int ni = 0; ni < nics.Length; ni++)
                    {
                        if (string.Equals(nics[ni].Id, s2.AdapterId, StringComparison.OrdinalIgnoreCase))
                        {
                            uint ifIdx = NetworkMonitor.TryGetInterfaceIndex(nics[ni]);
                            long ifSent;
                            long ifRecv;
                            int operStatus;
                            if (ifIdx == 0 || !NetworkMonitor.TryReadIfEntry(ifIdx, out ifSent, out ifRecv, out operStatus))
                            {
                                throw new InvalidOperationException("GetIfEntry2 failed on active adapter index " + ifIdx);
                            }
                            if (operStatus != NativeMethods.IF_OPER_STATUS_UP)
                            {
                                throw new InvalidOperationException("Unexpected GetIfEntry2 OperStatus: " + operStatus);
                            }
                            IPInterfaceStatistics ipStats = nics[ni].GetIPStatistics();
                            long diffRecv = Math.Abs(ifRecv - ipStats.BytesReceived);
                            long diffSent = Math.Abs(ifSent - ipStats.BytesSent);
                            lines.Add(string.Format("  GetIfEntry2 ok: idx={0} inDelta={1}B outDelta={2}B", ifIdx, diffRecv, diffSent));
                            break;
                        }
                    }
                }

                if (adapters != null && adapters.Count > 0)
                {
                    SpeedSample s3 = monitor.Sample(adapters[0].Id);
                    if (s3.UploadBytesPerSec < 0 || s3.DownloadBytesPerSec < 0)
                    {
                        throw new InvalidOperationException("Negative speed on explicit adapter.");
                    }
                }
            }, lines);

            allPassed &= Check("AppConfig Round-Trip", delegate
            {
                string tempFile = Path.Combine(Path.GetTempPath(), "concon_test_" + Guid.NewGuid().ToString("N") + ".ini");
                try
                {
                    SpeedUnit[] units = new SpeedUnit[]
                    {
                        SpeedUnit.KBps,
                        SpeedUnit.MBps,
                        SpeedUnit.Kbps,
                        SpeedUnit.Mbps
                    };

                    for (int i = 0; i < units.Length; i++)
                    {
                        AppConfig cfg = new AppConfig();
                        if (cfg.ScalePercent != AppConfig.DefaultScalePercent || cfg.ScalePercent != 50)
                        {
                            throw new InvalidOperationException("Default ScalePercent should be 50.");
                        }
                        if (cfg.Theme != ThemeMode.Pixel)
                        {
                            throw new InvalidOperationException("Default Theme should be Pixel.");
                        }

                        cfg.ScalePercent = 10;
                        if (cfg.ScalePercent != 50)
                        {
                            throw new InvalidOperationException("ScalePercent did not clamp lower bound to 50.");
                        }
                        cfg.ScalePercent = 200;
                        if (cfg.ScalePercent != 100)
                        {
                            throw new InvalidOperationException("ScalePercent did not clamp upper bound to 100.");
                        }

                        ThemeMode expectedTheme = (i % 2 == 0) ? ThemeMode.Classic : ThemeMode.Pixel;
                        cfg.AdapterId = "{TEST-ADAPTER-ID}";
                        cfg.Unit = units[i];
                        cfg.RefreshMs = 500;
                        cfg.ScalePercent = 75;
                        cfg.Theme = expectedTheme;

                        if (!cfg.SaveTo(tempFile))
                        {
                            throw new InvalidOperationException("SaveTo failed.");
                        }

                        AppConfig loaded = AppConfig.LoadFrom(tempFile);
                        AssertEqual("{TEST-ADAPTER-ID}", loaded.AdapterId);
                        if (loaded.Unit != units[i])
                        {
                            throw new InvalidOperationException("Unit did not round-trip: " + units[i]);
                        }
                        if (loaded.RefreshMs != 500)
                        {
                            throw new InvalidOperationException("RefreshMs did not round-trip.");
                        }
                        if (loaded.ScalePercent != 75)
                        {
                            throw new InvalidOperationException("ScalePercent did not round-trip.");
                        }
                        if (loaded.Theme != expectedTheme)
                        {
                            throw new InvalidOperationException("Theme did not round-trip: " + expectedTheme);
                        }
                        if (loaded.QuietMode)
                        {
                            throw new InvalidOperationException("Default QuietMode should be false.");
                        }
                        string savedText = File.ReadAllText(tempFile, Encoding.UTF8);
                        if (savedText.IndexOf("QuietMode", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            throw new InvalidOperationException("Default INI should not emit QuietMode key.");
                        }
                    }

                    AppConfig quietCfg = new AppConfig();
                    quietCfg.QuietMode = true;
                    if (!quietCfg.SaveTo(tempFile))
                    {
                        throw new InvalidOperationException("SaveTo failed for QuietMode.");
                    }
                    AppConfig quietLoaded = AppConfig.LoadFrom(tempFile);
                    if (!quietLoaded.QuietMode)
                    {
                        throw new InvalidOperationException("QuietMode=true did not round-trip.");
                    }
                }
                finally
                {
                    if (File.Exists(tempFile))
                    {
                        File.Delete(tempFile);
                    }
                }
            }, lines);

            allPassed &= Check("ChibiPixelArt & Menu Render", delegate
            {
                bool[] themes = new bool[] { false, true };
                int[] scales = new int[] { 2, 3 };
                for (int ti = 0; ti < themes.Length; ti++)
                {
                    bool isLight = themes[ti];
                    ChibiPalette palette = ChibiPalette.ForTheme(isLight);
                    for (int si = 0; si < scales.Length; si++)
                    {
                        int px = scales[si];
                        using (Bitmap bmp = new Bitmap(160, 80, PixelFormat.Format32bppArgb))
                        using (Graphics g = Graphics.FromImage(bmp))
                        {
                            g.Clear(Color.Transparent);
                            ChibiPixelArt.DrawMascot(g, 4, 4, px, palette);
                            ChibiPixelArt.DrawHeart(g, 60, 4, px, palette.AccentPink, palette.MascotHighlight);
                            ChibiPixelArt.DrawStatusGem(g, 90, 4, px, palette.DownGreen, false);
                            ChibiPixelArt.DrawStatusGem(g, 110, 4, px, palette.MutedText, true);
                            ChibiPixelArt.DrawExitCross(g, 130, 4, px, palette.UpRed);
                            ChibiPixelArt.DrawTinyUpDownArrows(g, 60, 30, px, palette.UpRed, palette.DownGreen);

                            AssertHasOpaquePixels(bmp, "ChibiPixelArt");
                        }

                        using (Region region = ChibiPixelArt.CreateSteppedRegion(180, 120, px))
                        {
                            if (region == null)
                            {
                                throw new InvalidOperationException("CreateSteppedRegion returned null.");
                            }
                        }
                    }
                }
            }, lines);

            allPassed &= Check("EmbeddedFonts & Font Render", delegate
            {
                if (!EmbeddedFonts.IsCustomPixelFontLoaded)
                {
                    throw new InvalidOperationException("DotGothic16 embedded font failed to load.");
                }
                if (!EmbeddedFonts.IsCustomClassicFontLoaded)
                {
                    throw new InvalidOperationException("IBM Plex Mono embedded font failed to load.");
                }

                lines.Add(string.Format("  Loaded fonts: Pixel={0}, Classic={1}",
                    EmbeddedFonts.PixelFamilyName,
                    EmbeddedFonts.ClassicFamilyName));

                int[] pcts = new int[] { 50, 75, 100 };
                ThemeMode[] modes = new ThemeMode[] { ThemeMode.Pixel, ThemeMode.Classic };
                for (int mi = 0; mi < modes.Length; mi++)
                {
                    IWidgetTheme theme = ThemeFactory.GetTheme(modes[mi]);
                    for (int pi = 0; pi < pcts.Length; pi++)
                    {
                        AppConfig cfg = new AppConfig();
                        cfg.Theme = modes[mi];
                        cfg.Unit = SpeedUnit.Mbps;
                        cfg.ScalePercent = pcts[pi];

                        ReadoutMetrics metrics = theme.MeasureReadout(40, 1.0f, cfg, "0.14 Mbps", "0.72 Mbps");
                        if (metrics.WidgetWidth <= 0 || metrics.WidgetHeight <= 0 || metrics.WidgetHeight > 40)
                        {
                            throw new InvalidOperationException(string.Format(
                                "Out-of-bounds metrics {0}x{1} for {2} at {3}%",
                                metrics.WidgetWidth,
                                metrics.WidgetHeight,
                                modes[mi],
                                pcts[pi]));
                        }

                        using (Bitmap bmp = new Bitmap(metrics.WidgetWidth, metrics.WidgetHeight, PixelFormat.Format32bppArgb))
                        using (Graphics g = Graphics.FromImage(bmp))
                        {
                            g.Clear(Color.Transparent);
                            theme.DrawReadout(
                                g,
                                new Size(metrics.WidgetWidth, metrics.WidgetHeight),
                                metrics,
                                false,
                                1.0f,
                                cfg,
                                "0.14 Mbps",
                                "0.72 Mbps");
                            AssertHasOpaquePixels(bmp, modes[mi] + " at " + pcts[pi] + "%");
                        }
                    }
                }
            }, lines);

            allPassed &= Check("Theme Polymorphism", delegate
            {
                if (NativeMethods.GetParent(IntPtr.Zero) != IntPtr.Zero)
                {
                    throw new InvalidOperationException("GetParent(IntPtr.Zero) should return IntPtr.Zero.");
                }

                ThemeMode[] modes = new ThemeMode[] { ThemeMode.Classic, ThemeMode.Pixel };
                for (int i = 0; i < modes.Length; i++)
                {
                    AppConfig cfg = new AppConfig();
                    cfg.Theme = modes[i];
                    cfg.Unit = SpeedUnit.Mbps;
                    cfg.ScalePercent = 75;

                    IWidgetTheme theme = ThemeFactory.GetTheme(modes[i]);
                    if (theme.Mode != modes[i])
                    {
                        throw new InvalidOperationException("ThemeFactory returned wrong mode.");
                    }

                    ReadoutMetrics metrics = theme.MeasureReadout(40, 1.0f, cfg, "0.14 Mbps", "0.72 Mbps");
                    if (metrics.WidgetWidth <= 0 || metrics.WidgetHeight <= 0)
                    {
                        throw new InvalidOperationException("Invalid metrics for theme " + modes[i]);
                    }

                    using (Bitmap bmp = new Bitmap(metrics.WidgetWidth, metrics.WidgetHeight, PixelFormat.Format32bppArgb))
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.Clear(Color.Transparent);
                        theme.DrawReadout(
                            g,
                            new Size(metrics.WidgetWidth, metrics.WidgetHeight),
                            metrics,
                            false,
                            1.0f,
                            cfg,
                            "0.14 Mbps",
                            "0.72 Mbps");
                        AssertHasOpaquePixels(bmp, "Theme " + modes[i]);
                    }
                }
            }, lines);

            allPassed &= Check("ContextMenu Credit Row", delegate
            {
                ThemeMode[] modes = new ThemeMode[] { ThemeMode.Classic, ThemeMode.Pixel };
                for (int i = 0; i < modes.Length; i++)
                {
                    AppConfig cfg = new AppConfig();
                    cfg.Theme = modes[i];
                    using (MenuSession session = ContextMenuBuilder.Build(cfg, false, 1.0f, "Wi-Fi", null, null, null))
                    {
                        int count = session.Menu.Items.Count;
                        if (count < 2)
                        {
                            throw new InvalidOperationException("Menu has fewer than 2 items.");
                        }

                        ToolStripItem exitItem = session.Menu.Items[count - 2];
                        ToolStripItem creditItem = session.Menu.Items[count - 1];
                        AssertEqual("Exit", exitItem.Text);
                        AssertEqual("Who?", creditItem.Text);
                        AssertEqual("https://github.com/cNthnael", creditItem.ToolTipText);

                        if (modes[i] == ThemeMode.Pixel)
                        {
                            if (!(creditItem.Tag is MenuItemKind) || (MenuItemKind)creditItem.Tag != MenuItemKind.Credit)
                            {
                                throw new InvalidOperationException("Pixel credit item missing MenuItemKind.Credit tag.");
                            }
                        }
                        else if (modes[i] == ThemeMode.Classic)
                        {
                            if (creditItem.ForeColor.ToArgb() == SystemColors.MenuText.ToArgb())
                            {
                                throw new InvalidOperationException("Classic credit item ForeColor was not dimmed.");
                            }
                        }

                        ToolStripMenuItem refreshMenu = null;
                        for (int idx = 0; idx < count; idx++)
                        {
                            ToolStripMenuItem candidate = session.Menu.Items[idx] as ToolStripMenuItem;
                            if (candidate != null && string.Equals(candidate.Text, "Refresh", StringComparison.Ordinal))
                            {
                                refreshMenu = candidate;
                                break;
                            }
                        }
                        if (refreshMenu == null || refreshMenu.DropDownItems.Count != 3)
                        {
                            throw new InvalidOperationException("Refresh submenu missing or does not contain 3 items.");
                        }
                        AssertEqual("0.5s (Fast)", refreshMenu.DropDownItems[0].Text);
                        AssertEqual("1s (Default)", refreshMenu.DropDownItems[1].Text);
                        AssertEqual("2s (Saver)", refreshMenu.DropDownItems[2].Text);
                    }
                }
            }, lines);

            allPassed &= Check("Stability Tracker & Live Mascot", delegate
            {
                // 1. Zero speed for 8 seconds should never trigger
                SampleStabilityTracker zeroTracker = new SampleStabilityTracker();
                for (int t = 0; t <= 8; t++)
                {
                    SpeedSample s = new SpeedSample();
                    s.IsConnected = true;
                    s.DownloadBytesPerSec = 0.0;
                    if (zeroTracker.Record(s, t))
                    {
                        throw new InvalidOperationException("Triggered on zero speed.");
                    }
                }

                // 2. Idle trickle (5 KB/s, 10s, NO prior active burst) should never trigger
                SampleStabilityTracker trickleTracker = new SampleStabilityTracker();
                for (int t = 0; t <= 10; t++)
                {
                    SpeedSample s = new SpeedSample();
                    s.IsConnected = true;
                    s.DownloadBytesPerSec = 5.0 * 1024.0;
                    if (trickleTracker.Record(s, t))
                    {
                        throw new InvalidOperationException("Triggered on idle trickle at t=" + t);
                    }
                }

                // 3. Active burst (150 KB/s at t=0..1) followed by slow crawl (8 KB/s):
                //    false at t=2..6 (< 5s from t=2), true at t=7 (5s held)
                SampleStabilityTracker slowTracker = new SampleStabilityTracker();
                for (int t = 0; t <= 1; t++)
                {
                    SpeedSample burst = new SpeedSample();
                    burst.IsConnected = true;
                    burst.DownloadBytesPerSec = 150.0 * 1024.0;
                    if (slowTracker.Record(burst, t))
                    {
                        throw new InvalidOperationException("Triggered during initial burst at t=" + t);
                    }
                }
                for (int t = 2; t <= 6; t++)
                {
                    SpeedSample crawl = new SpeedSample();
                    crawl.IsConnected = true;
                    crawl.DownloadBytesPerSec = 8.0 * 1024.0;
                    if (slowTracker.Record(crawl, t))
                    {
                        throw new InvalidOperationException("Triggered slow too early at t=" + t);
                    }
                }
                SpeedSample slowAtSeven = new SpeedSample();
                slowAtSeven.IsConnected = true;
                slowAtSeven.DownloadBytesPerSec = 8.0 * 1024.0;
                if (!slowTracker.Record(slowAtSeven, 7.0))
                {
                    throw new InvalidOperationException("Post-burst slow crawl did not trigger at t=7.");
                }

                // 4. Edge-trigger hysteresis: remaining at 8 KB/s even past 300s cooldown never re-fires
                for (int t = 8; t <= 350; t++)
                {
                    SpeedSample stillSlow = new SpeedSample();
                    stillSlow.IsConnected = true;
                    stillSlow.DownloadBytesPerSec = 8.0 * 1024.0;
                    if (slowTracker.Record(stillSlow, t))
                    {
                        throw new InvalidOperationException("Re-fired while still in same slow episode at t=" + t);
                    }
                }

                // 5. Exit condition (0 B/s for 4s at t=351..354), then new burst (t=355), then slow crawl (t=356..361) -> re-arms and fires
                for (int t = 351; t <= 354; t++)
                {
                    SpeedSample idleExit = new SpeedSample();
                    idleExit.IsConnected = true;
                    idleExit.DownloadBytesPerSec = 0.0;
                    if (slowTracker.Record(idleExit, t))
                    {
                        throw new InvalidOperationException("Unexpected trigger during idle exit at t=" + t);
                    }
                }
                SpeedSample secondBurst = new SpeedSample();
                secondBurst.IsConnected = true;
                secondBurst.DownloadBytesPerSec = 150.0 * 1024.0;
                if (slowTracker.Record(secondBurst, 355.0))
                {
                    throw new InvalidOperationException("Unexpected trigger on second burst.");
                }
                for (int t = 356; t <= 360; t++)
                {
                    SpeedSample crawl2 = new SpeedSample();
                    crawl2.IsConnected = true;
                    crawl2.DownloadBytesPerSec = 8.0 * 1024.0;
                    if (slowTracker.Record(crawl2, t))
                    {
                        throw new InvalidOperationException("Re-armed slow crawl fired early at t=" + t);
                    }
                }
                SpeedSample crawl2Trigger = new SpeedSample();
                crawl2Trigger.IsConnected = true;
                crawl2Trigger.DownloadBytesPerSec = 8.0 * 1024.0;
                if (!slowTracker.Record(crawl2Trigger, 361.0))
                {
                    throw new InvalidOperationException("Slow tracker failed to re-arm after exit + burst.");
                }

                // 6. Low constant chatter (10 KB/s without burst) never triggers
                SampleStabilityTracker lowConstTracker = new SampleStabilityTracker();
                for (int t = 0; t <= 10; t++)
                {
                    SpeedSample s = new SpeedSample();
                    s.IsConnected = true;
                    s.DownloadBytesPerSec = 10.0 * 1024.0;
                    if (lowConstTracker.Record(s, t))
                    {
                        throw new InvalidOperationException("Triggered on low constant chatter at t=" + t);
                    }
                }

                // 7. Real constant transfer (2.5 MB/s +/- 2%): false < 5s, true at 5s
                SampleStabilityTracker constTracker = new SampleStabilityTracker();
                double[] constOffsets = new double[] { 1.00, 1.01, 0.99, 1.02, 0.98, 1.01 };
                for (int t = 0; t < 5; t++)
                {
                    SpeedSample s = new SpeedSample();
                    s.IsConnected = true;
                    s.DownloadBytesPerSec = 2.5 * 1024.0 * 1024.0 * constOffsets[t];
                    if (constTracker.Record(s, t))
                    {
                        throw new InvalidOperationException("Triggered constant too early at t=" + t);
                    }
                }
                SpeedSample constAtFive = new SpeedSample();
                constAtFive.IsConnected = true;
                constAtFive.DownloadBytesPerSec = 2.5 * 1024.0 * 1024.0 * constOffsets[5];
                if (!constTracker.Record(constAtFive, 5.0))
                {
                    throw new InvalidOperationException("Constant streak did not trigger at 5s.");
                }

                // 8. Bark and Meow WAV headers and audio energy
                byte[][] audioClips = new byte[][] { ChimePlayer.BuildBarkWav(), ChimePlayer.BuildMeowWav() };
                for (int ci = 0; ci < audioClips.Length; ci++)
                {
                    byte[] wav = audioClips[ci];
                    if (wav == null || wav.Length <= 1000)
                    {
                        throw new InvalidOperationException("WAV buffer is unexpectedly small for clip " + ci);
                    }
                    AssertEqual("RIFF", Encoding.ASCII.GetString(wav, 0, 4));
                    AssertEqual("WAVE", Encoding.ASCII.GetString(wav, 8, 4));

                    long energy = 0;
                    for (int idx = 44; idx + 1 < wav.Length; idx += 2)
                    {
                        short sampleVal = BitConverter.ToInt16(wav, idx);
                        energy += Math.Abs((int)sampleVal);
                    }
                    if (energy == 0)
                    {
                        throw new InvalidOperationException("WAV clip " + ci + " contains zero audio energy.");
                    }
                }

                // 9. Animated Dog and Cat MascotPose rendering
                ChibiPalette palette = ChibiPalette.ForTheme(false);
                MascotPose[] poses = new MascotPose[6];
                poses[0] = MascotPose.ComputeAlivePose(100, 400, new Point(100, 100), new Point(200, 50), MascotSpecies.Dog);
                poses[1] = MascotPose.ComputeAlivePose(2000, 0, new Point(100, 100), new Point(40, 160), MascotSpecies.Dog);
                poses[2] = MascotPose.ComputeAlivePose(100, 450, new Point(100, 100), new Point(200, 50), MascotSpecies.Cat);
                poses[3] = MascotPose.ComputeAlivePose(2000, 0, new Point(100, 100), new Point(40, 160), MascotSpecies.Cat);
                poses[4] = poses[3];
                poses[4].Blink = true;
                poses[5].Species = MascotSpecies.Cat;
                poses[5].HappySquint = true;
                poses[5].MeowOpen = true;

                for (int pi = 0; pi < poses.Length; pi++)
                {
                    using (Bitmap bmp = new Bitmap(96, 80, PixelFormat.Format32bppArgb))
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.Clear(Color.Transparent);
                        ChibiPixelArt.DrawMascot(g, 12, 12, 3, palette, poses[pi]);
                        AssertHasOpaquePixels(bmp, "MascotPose[" + pi + "]");
                    }
                }

                // 10. Logo triple-click toggle & sleeping eyes state
                int tripleToggleCount = 0;
                using (ChibiMenuHeaderControl header = new ChibiMenuHeaderControl(false, 1.0f, "Wi-Fi", 188))
                {
                    header.ConfigureHiddenToggle(false, delegate
                    {
                        tripleToggleCount++;
                    });

                    // Slow clicks should not toggle
                    if (header.RegisterLogoClick(0) || header.RegisterLogoClick(1200) || header.RegisterLogoClick(2400))
                    {
                        throw new InvalidOperationException("Slow clicks falsely triggered triple-click toggle.");
                    }
                    if (tripleToggleCount != 0 || header.IsQuietMode)
                    {
                        throw new InvalidOperationException("Slow clicks altered QuietMode state.");
                    }

                    // Rapid triple-click turns QuietMode ON (sleeping eyes)
                    header.RegisterLogoClick(4000);
                    header.RegisterLogoClick(4150);
                    if (!header.RegisterLogoClick(4300))
                    {
                        throw new InvalidOperationException("Rapid triple-click did not trigger QuietMode toggle.");
                    }
                    if (tripleToggleCount != 1 || !header.IsQuietMode || !header.CurrentPose.Blink)
                    {
                        throw new InvalidOperationException("QuietMode ON state or sleeping eyes invalid.");
                    }

                    // Second rapid triple-click turns QuietMode OFF (eyes open)
                    header.RegisterLogoClick(6000);
                    header.RegisterLogoClick(6150);
                    if (!header.RegisterLogoClick(6300))
                    {
                        throw new InvalidOperationException("Second triple-click did not trigger QuietMode toggle.");
                    }
                    if (tripleToggleCount != 2 || header.IsQuietMode || header.CurrentPose.Blink)
                    {
                        throw new InvalidOperationException("QuietMode OFF state invalid.");
                    }
                }
            }, lines);

            string output = string.Join(Environment.NewLine, lines.ToArray());
            Console.WriteLine(output);

            if (!string.IsNullOrEmpty(logPath))
            {
                try
                {
                    File.WriteAllText(logPath, output + Environment.NewLine, Encoding.UTF8);
                }
                catch
                {
                }
            }

            // rave was here. all checks green.
            return allPassed ? 0 : 1;
        }

        private static void AssertHasOpaquePixels(Bitmap bmp, string context)
        {
            for (int y = 0; y < bmp.Height; y++)
            {
                for (int x = 0; x < bmp.Width; x++)
                {
                    if (bmp.GetPixel(x, y).A > 0)
                    {
                        return;
                    }
                }
            }
            throw new InvalidOperationException(context + " rendered zero opaque pixels.");
        }

        private static bool Check(string name, Action action, List<string> lines)
        {
            try
            {
                action();
                lines.Add("PASS: " + name);
                return true;
            }
            catch (Exception ex)
            {
                lines.Add("FAIL: " + name + " -> " + ex.Message);
                return false;
            }
        }

        private static void AssertEqual(string expected, string actual)
        {
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(string.Format("Expected '{0}', got '{1}'.", expected, actual));
            }
        }
    }
}
