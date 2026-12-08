using System;
using System.IO;
using System.Media;
using System.Text;

namespace ConCon.Platform
{
    internal sealed class ChimePlayer : IDisposable
    {
        private const int SampleRate = 22050;

        private MemoryStream _stream;
        private SoundPlayer _player;
        private bool _disposed;

        public void PlayBark()
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                if (_player == null)
                {
                    byte[] wav = BuildBarkWav();
                    _stream = new MemoryStream(wav, false);
                    _player = new SoundPlayer(_stream);
                    _player.Load();
                }

                _stream.Position = 0;
                _player.Play();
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
                        sample = SynthesizeSyllable(u, freq, dt, ref phase, ref noiseState);
                    }
                    else if (t >= 0.255 && t < 0.415)
                    {
                        double u = (t - 0.255) / 0.160;
                        double freq = (u < 0.30)
                            ? 480.0 + (790.0 - 480.0) * (u / 0.30)
                            : 790.0 + (500.0 - 790.0) * ((u - 0.30) / 0.70);
                        sample = SynthesizeSyllable(u, freq, dt, ref phase, ref noiseState);
                    }
                    else
                    {
                        phase = 0.0;
                    }

                    int pcm = (int)Math.Round(sample * 0.42 * 32767.0);
                    if (pcm > short.MaxValue)
                    {
                        pcm = short.MaxValue;
                    }
                    else if (pcm < short.MinValue)
                    {
                        pcm = short.MinValue;
                    }
                    writer.Write((short)pcm);
                }
            }

            return buffer;
        }

        private static double SynthesizeSyllable(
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

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;

            if (_player != null)
            {
                try
                {
                    _player.Stop();
                }
                catch
                {
                }
                _player.Dispose();
                _player = null;
            }

            if (_stream != null)
            {
                _stream.Dispose();
                _stream = null;
            }
        }
    }
}
