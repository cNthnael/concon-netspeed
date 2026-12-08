using System;
using System.IO;
using System.Media;
using System.Text;
using ConCon.Core;

namespace ConCon.Platform
{
    internal sealed class ChimePlayer : IDisposable
    {
        private const int SampleRate = 22050;

        private MemoryStream _dogStream;
        private SoundPlayer _dogPlayer;
        private MemoryStream _catStream;
        private SoundPlayer _catPlayer;
        private bool _disposed;

        public void Play(MascotSpecies species)
        {
            if (species == MascotSpecies.Cat)
            {
                PlayMeow();
            }
            else
            {
                PlayBark();
            }
        }

        public void PlayBark()
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                if (_dogPlayer == null)
                {
                    byte[] wav = BuildBarkWav();
                    _dogStream = new MemoryStream(wav, false);
                    _dogPlayer = new SoundPlayer(_dogStream);
                    _dogPlayer.Load();
                }

                _dogStream.Position = 0;
                _dogPlayer.Play();
            }
            catch
            {
            }
        }

        public void PlayMeow()
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                if (_catPlayer == null)
                {
                    byte[] wav = BuildMeowWav();
                    _catStream = new MemoryStream(wav, false);
                    _catPlayer = new SoundPlayer(_catStream);
                    _catPlayer.Load();
                }

                _catStream.Position = 0;
                _catPlayer.Play();
            }
            catch
            {
            }
        }

        public static byte[] BuildBarkWav()
        {
            const double totalSeconds = 0.455;
            int totalSamples = (int)Math.Round(SampleRate * totalSeconds);
            int dataBytes = totalSamples * 2;
            byte[] buffer = new byte[44 + dataBytes];

            using (MemoryStream ms = new MemoryStream(buffer))
            using (BinaryWriter writer = new BinaryWriter(ms, Encoding.ASCII))
            {
                WriteWaveHeader(writer, dataBytes);

                double phase = 0.0;
                uint noiseState = 0x51A9F321u;
                double dt = 1.0 / SampleRate;

                for (int i = 0; i < totalSamples; i++)
                {
                    double t = i * dt;
                    double sample = 0.0;

                    if (t >= 0.0 && t < 0.140)
                    {
                        double u = t / 0.140;
                        double freq = (u < 0.32)
                            ? 430.0 + (700.0 - 430.0) * (u / 0.32)
                            : 700.0 + (460.0 - 700.0) * ((u - 0.32) / 0.68);
                        sample = SynthesizeDogSyllable(u, freq, dt, ref phase, ref noiseState);
                    }
                    else if (t >= 0.255 && t < 0.415)
                    {
                        double u = (t - 0.255) / 0.160;
                        double freq = (u < 0.30)
                            ? 480.0 + (790.0 - 480.0) * (u / 0.30)
                            : 790.0 + (500.0 - 790.0) * ((u - 0.30) / 0.70);
                        sample = SynthesizeDogSyllable(u, freq, dt, ref phase, ref noiseState);
                    }
                    else
                    {
                        phase = 0.0;
                    }

                    writer.Write(ClampPcm(sample * 0.42));
                }
            }

            return buffer;
        }

        public static byte[] BuildMeowWav()
        {
            const double totalSeconds = 0.620;
            int totalSamples = (int)Math.Round(SampleRate * totalSeconds);
            int dataBytes = totalSamples * 2;
            byte[] buffer = new byte[44 + dataBytes];

            using (MemoryStream ms = new MemoryStream(buffer))
            using (BinaryWriter writer = new BinaryWriter(ms, Encoding.ASCII))
            {
                WriteWaveHeader(writer, dataBytes);

                double phase = 0.0;
                double dt = 1.0 / SampleRate;

                for (int i = 0; i < totalSamples; i++)
                {
                    double t = i * dt;
                    double sample = 0.0;

                    if (t >= 0.0 && t < 0.210)
                    {
                        double u = t / 0.210;
                        double freq;
                        if (u < 0.14)
                        {
                            freq = 620.0 + (940.0 - 620.0) * (u / 0.14);
                        }
                        else if (u < 0.55)
                        {
                            freq = 940.0 + (1040.0 - 940.0) * ((u - 0.14) / 0.41) + 11.0 * Math.Sin(2.0 * Math.PI * 18.0 * t);
                        }
                        else
                        {
                            freq = 1040.0 + (720.0 - 1040.0) * ((u - 0.55) / 0.45);
                        }
                        sample = SynthesizeCatSyllable(u, freq, dt, ref phase);
                    }
                    else if (t >= 0.340 && t < 0.580)
                    {
                        double u = (t - 0.340) / 0.240;
                        double freq;
                        if (u < 0.14)
                        {
                            freq = 680.0 + (1020.0 - 680.0) * (u / 0.14);
                        }
                        else if (u < 0.52)
                        {
                            freq = 1020.0 + (1140.0 - 1020.0) * ((u - 0.14) / 0.38) + 12.0 * Math.Sin(2.0 * Math.PI * 19.0 * t);
                        }
                        else
                        {
                            freq = 1140.0 + (760.0 - 1140.0) * ((u - 0.52) / 0.48);
                        }
                        sample = SynthesizeCatSyllable(u, freq, dt, ref phase);
                    }
                    else
                    {
                        phase = 0.0;
                    }

                    writer.Write(ClampPcm(sample * 0.38));
                }
            }

            return buffer;
        }

        private static void WriteWaveHeader(BinaryWriter writer, int dataBytes)
        {
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataBytes);
            writer.Write(Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(SampleRate);
            writer.Write(SampleRate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(dataBytes);
        }

        private static short ClampPcm(double normalized)
        {
            int pcm = (int)Math.Round(normalized * 32767.0);
            if (pcm > short.MaxValue)
            {
                return short.MaxValue;
            }
            if (pcm < short.MinValue)
            {
                return short.MinValue;
            }
            return (short)pcm;
        }

        private static double SynthesizeDogSyllable(
            double u,
            double freq,
            double dt,
            ref double phase,
            ref uint noiseState)
        {
            phase += 2.0 * Math.PI * freq * dt;
            if (phase > 2.0 * Math.PI * 64.0)
            {
                phase -= 2.0 * Math.PI * 64.0;
            }

            double voice =
                0.60 * Math.Sin(phase) +
                0.30 * Math.Sin(2.0 * phase) +
                0.14 * Math.Sin(3.0 * phase) +
                0.06 * Math.Sin(4.0 * phase);

            double breath = 0.0;
            if (u < 0.18)
            {
                noiseState = noiseState * 1664525u + 1013904223u;
                double white = ((noiseState >> 16) / 32768.0) - 1.0;
                breath = white * (1.0 - (u / 0.18)) * 0.14;
            }

            double attack = Math.Min(1.0, u / 0.08);
            double decay = Math.Pow(Math.Max(0.0, 1.0 - u), 1.35);
            return (voice + breath) * attack * decay;
        }

        private static double SynthesizeCatSyllable(
            double u,
            double freq,
            double dt,
            ref double phase)
        {
            phase += 2.0 * Math.PI * freq * dt;
            if (phase > 2.0 * Math.PI * 64.0)
            {
                phase -= 2.0 * Math.PI * 64.0;
            }

            double voice =
                0.52 * Math.Sin(phase) +
                0.32 * Math.Sin(2.0 * phase) +
                0.16 * Math.Sin(3.0 * phase) +
                0.08 * Math.Sin(4.0 * phase);

            double attack = Math.Min(1.0, u / 0.10);
            double decay = Math.Pow(Math.Max(0.0, 1.0 - u), 1.15);
            return voice * attack * decay;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;

            DisposePlayer(ref _dogPlayer, ref _dogStream);
            DisposePlayer(ref _catPlayer, ref _catStream);
        }

        private static void DisposePlayer(ref SoundPlayer player, ref MemoryStream stream)
        {
            if (player != null)
            {
                try
                {
                    player.Stop();
                }
                catch
                {
                }
                player.Dispose();
                player = null;
            }

            if (stream != null)
            {
                stream.Dispose();
                stream = null;
            }
        }
    }
}
