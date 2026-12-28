using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace CapyCursor
{
    // Compact single-copy 16 kHz procedural pet audio engine (~140 KB total RAM).
    // Clips synthesize lazily on first play and are shared immutably across instances (zero startup/silent cost).
    internal sealed class AudioEngine : IDisposable
    {
        const int SampleRate = 16000;

        public static readonly string[] CueNames =
        {
            "squeak", "pat", "tap", "both", "purr", "munch",
            "roll", "pop", "dizzy", "sleep", "wake", "drop",
            "peer_ping", "peer_send"
        };

        static readonly Dictionary<string, int> CueIndex = BuildCueIndex();
        static readonly short[][] SharedClips = new short[CueNames.Length][];
        static readonly object ClipLock = new object();

        readonly object gate = new object();
        readonly AutoResetEvent wakeEvent;
        readonly Thread worker;
        readonly bool silentMode;
        readonly Random jitterRng = new Random(1337);

        public readonly HashSet<string> TriggeredCues = new HashSet<string>();

        int volumePercent = 35;
        int pendingCueIndex = -1;
        bool stopRequested, exiting, disposed;

        public int VolumePercent { get { return volumePercent; } }

        static Dictionary<string, int> BuildCueIndex()
        {
            Dictionary<string, int> map = new Dictionary<string, int>(CueNames.Length);
            for (int i = 0; i < CueNames.Length; i++) map[CueNames[i]] = i;
            return map;
        }

        public AudioEngine(bool silent)
        {
            silentMode = silent;
            if (!silentMode)
            {
                wakeEvent = new AutoResetEvent(false);
                worker = new Thread(AudioThreadLoop) { IsBackground = true, Name = "CapyCursor.Audio" };
                worker.Start();
            }
        }

        public void SetVolume(int percent)
        {
            percent = (int)MathUtil.Clamp(percent, 0, 100);
            if (percent == volumePercent) return;
            lock (gate)
            {
                volumePercent = percent;
                if (volumePercent == 0) { stopRequested = true; pendingCueIndex = -1; }
            }
            if (!silentMode) wakeEvent.Set();
        }

        public bool Muted { get; set; }

        public void Play(string cueName)
        {
            if (Muted || string.IsNullOrEmpty(cueName) || volumePercent <= 0) return;
            int idx;
            if (!CueIndex.TryGetValue(cueName, out idx)) return;
            if (silentMode) { TriggeredCues.Add(cueName); return; }
            lock (gate) { pendingCueIndex = idx; stopRequested = false; }
            wakeEvent.Set();
        }

        // Warm ascending two-tone marimba/bell doorbell chime (E5 -> A5) when a friend pet reaches out.
        public void PlayPeerPing() { Play("peer_ping"); }

        // Light breezy ascending note-whoosh (C5 -> G5) when launching a paper airplane / handing off a task.
        public void PlayPeerSend() { Play("peer_send"); }

        public void Stop()
        {
            if (silentMode) return;
            lock (gate) { pendingCueIndex = -1; stopRequested = true; }
            wakeEvent.Set();
        }

        static short[] GetOrBuildClip(int cueIdx)
        {
            short[] clip = SharedClips[cueIdx];
            if (clip != null) return clip;
            lock (ClipLock)
            {
                clip = SharedClips[cueIdx];
                if (clip != null) return clip;
                clip = SynthesizeClip(cueIdx);
                SharedClips[cueIdx] = clip;
                return clip;
            }
        }

        static short[] SynthesizeClip(int idx)
        {
            double ph = 0;
            switch (idx)
            {
                case 0: // squeak
                    return MakeWarm(0.26, 0.48, delegate(double t, double u) {
                        double env = Math.Sin(Math.Pow(u, 0.65) * Math.PI);
                        ph += MathUtil.TwoPi * (610.0 + 340.0 * Math.Sin(u * Math.PI * 1.15) + 34.0 * Math.Sin(t * 54.0)) / SampleRate;
                        return (0.70 * Math.Sin(ph) + 0.22 * Math.Sin(ph * 2.0) + 0.08 * Math.Sin(ph * 3.0) + 0.20 * Math.Sin(MathUtil.TwoPi * 160.0 * t)) * env * 0.72;
                    });
                case 1: // pat
                case 2: // tap
                {
                    double pitch = idx == 1 ? 185.0 : 230.0;
                    return MakeWarm(0.085, 0.38, delegate(double t, double u) {
                        double env = Math.Exp(-u * 6.5) * MathUtil.SmoothStep(0.0, 0.08, u);
                        ph += MathUtil.TwoPi * (pitch * (1.22 - 0.52 * u)) / SampleRate;
                        return (Math.Sin(ph) * 0.82 + Math.Sin(ph * 2.0) * 0.18) * env * 0.74;
                    });
                }
                case 3: // both
                    return MakeWarm(0.15, 0.42, delegate(double t, double u) {
                        double hit1 = Math.Exp(-u * 10.0) * MathUtil.SmoothStep(0.0, 0.05, u);
                        double hit2 = u > 0.22 ? Math.Exp(-(u - 0.22) * 9.0) * MathUtil.SmoothStep(0.22, 0.28, u) : 0.0;
                        ph += MathUtil.TwoPi * (205.0 + 170.0 * hit2) / SampleRate;
                        return Math.Sin(ph) * (hit1 * 0.7 + hit2 * 0.85) * 0.78;
                    });
                case 4: // purr
                    return MakeWarm(0.68, 0.28, delegate(double t, double u) {
                        double flutter = 0.55 + 0.45 * Math.Sin(MathUtil.TwoPi * 18.5 * t);
                        ph += MathUtil.TwoPi * (104.0 + 12.0 * Math.Sin(u * MathUtil.TwoPi)) / SampleRate;
                        return (0.68 * Math.Sin(ph) + 0.24 * Math.Sin(ph * 2.0) + 0.08 * Math.Sin(ph * 3.0)) * flutter * Math.Sin(u * Math.PI) * 0.50;
                    });
                case 5: // munch
                {
                    Random r = new Random(42);
                    return MakeWarm(0.21, 0.45, delegate(double t, double u) {
                        double d1 = (u - 0.22) / 0.11, d2 = (u - 0.66) / 0.12;
                        double burst = Math.Exp(-(d1 * d1)) + Math.Exp(-(d2 * d2)) * 0.85;
                        return ((r.NextDouble() * 2.0 - 1.0) * 0.50 + Math.Sin(MathUtil.TwoPi * (390.0 + 240.0 * u) * t) * 0.50) * burst * 0.54;
                    });
                }
                case 6: // roll
                    return MakeWarm(0.42, 0.35, delegate(double t, double u) {
                        double env = Math.Sin(u * Math.PI);
                        ph += MathUtil.TwoPi * (185.0 + 240.0 * env) / SampleRate;
                        return Math.Sin(ph) * env * 0.50;
                    });
                case 7: // pop
                    return MakeWarm(0.17, 0.52, delegate(double t, double u) {
                        double env = Math.Exp(-u * 4.8) * MathUtil.SmoothStep(0.0, 0.06, u);
                        ph += MathUtil.TwoPi * (285.0 + 465.0 * Math.Pow(u, 0.55)) / SampleRate;
                        return (Math.Sin(ph) * 0.84 + Math.Sin(ph * 2.0) * 0.16) * env * 0.70;
                    });
                case 8: // dizzy
                    return MakeWarm(0.52, 0.38, delegate(double t, double u) {
                        ph += MathUtil.TwoPi * (360.0 - 130.0 * u + 78.0 * Math.Sin(MathUtil.TwoPi * 7.2 * t)) / SampleRate;
                        return Math.Sin(ph) * Math.Sin(u * Math.PI) * 0.48;
                    });
                case 9: // sleep
                    return MakeWarm(0.60, 0.25, delegate(double t, double u) {
                        ph += MathUtil.TwoPi * (148.0 - 38.0 * u) / SampleRate;
                        return Math.Sin(ph) * Math.Sin(u * Math.PI) * 0.24;
                    });
                case 10: // wake
                    return MakeWarm(0.40, 0.42, delegate(double t, double u) {
                        double f = 310.0 + 245.0 * MathUtil.SmoothStep(0.0, 0.75, u) - 75.0 * MathUtil.SmoothStep(0.75, 1.0, u);
                        ph += MathUtil.TwoPi * f / SampleRate;
                        return (0.76 * Math.Sin(ph) + 0.24 * Math.Sin(ph * 2.0)) * Math.Sin(u * Math.PI) * 0.46;
                    });
                case 12: // peer_ping: warm ascending E5 -> A5 marimba/bell chime with gentle sparkle harmonic
                    return MakeWarm(0.48, 0.56, delegate(double t, double u) {
                        double tail = MathUtil.SmoothStep(1.0, 0.88, u);
                        double env1 = MathUtil.SmoothStep(0.0, 0.012, t) * Math.Exp(-t * 8.2);
                        double w1 = MathUtil.TwoPi * 659.25 * t; // E5
                        double tone1 = (0.68 * Math.Sin(w1) + 0.21 * Math.Sin(w1 * 2.0) + 0.11 * Math.Sin(w1 * 3.0) * Math.Exp(-t * 15.0)) * env1;

                        double tone2 = 0.0;
                        if (t >= 0.145)
                        {
                            double t2 = t - 0.145;
                            double env2 = MathUtil.SmoothStep(0.0, 0.012, t2) * Math.Exp(-t2 * 6.8);
                            double w2 = MathUtil.TwoPi * 880.0 * t2; // A5
                            double sparkle = Math.Sin(MathUtil.TwoPi * 1318.5 * t2) * Math.Exp(-t2 * 13.5); // E6 soft bell sparkle
                            tone2 = (0.64 * Math.Sin(w2) + 0.22 * Math.Sin(w2 * 2.0) + 0.14 * sparkle) * env2;
                        }
                        return (tone1 * 0.86 + tone2 * 0.96) * tail * 0.64;
                    });
                case 13: // peer_send: light breezy ascending C5 -> G5 paper-airplane note-whoosh
                {
                    Random r = new Random(77);
                    double airLp = 0.0;
                    return MakeWarm(0.36, 0.52, delegate(double t, double u) {
                        double f = 523.25 + (783.99 - 523.25) * MathUtil.SmoothStep(0.06, 0.68, u) + 46.0 * MathUtil.SmoothStep(0.68, 1.0, u);
                        ph += MathUtil.TwoPi * f / SampleRate;
                        double env = MathUtil.SmoothStep(0.0, 0.06, u) * Math.Exp(-u * 2.5) * MathUtil.SmoothStep(1.0, 0.84, u);
                        double glide = (0.72 * Math.Sin(ph) + 0.20 * Math.Sin(ph * 2.0) + 0.08 * Math.Sin(ph * 3.0)) * env;

                        double peakBell = 0.0;
                        if (t >= 0.115)
                        {
                            double tp = t - 0.115;
                            double ep = MathUtil.SmoothStep(0.0, 0.012, tp) * Math.Exp(-tp * 9.5);
                            double wp = MathUtil.TwoPi * 783.99 * tp; // G5 chime crest
                            peakBell = (0.55 * Math.Sin(wp) + 0.25 * Math.Sin(wp * 2.0) * Math.Exp(-tp * 14.0)) * ep;
                        }

                        airLp += ((r.NextDouble() * 2.0 - 1.0) - airLp) * 0.22;
                        double breeze = airLp * Math.Sin(u * Math.PI) * 0.18;
                        double tail = MathUtil.SmoothStep(1.0, 0.86, u);
                        return (glide * 0.72 + peakBell * 0.44 + breeze) * tail * 0.66;
                    });
                }
                default: // drop (11)
                    return MakeWarm(0.10, 0.40, delegate(double t, double u) {
                        double env = Math.Exp(-u * 6.0) * MathUtil.SmoothStep(0.0, 0.08, u);
                        ph += MathUtil.TwoPi * (330.0 - 180.0 * u) / SampleRate;
                        return Math.Sin(ph) * env * 0.55;
                    });
            }
        }

        static short[] MakeWarm(double seconds, double smoothAlpha, Func<double, double, double> fn)
        {
            int n = (int)(SampleRate * seconds);
            short[] buf = new short[n];
            double lp = 0.0, invSr = 1.0 / SampleRate, invN = 1.0 / Math.Max(1, n - 1);
            for (int i = 0; i < n; i++)
            {
                lp += (MathUtil.Clamp(fn(i * invSr, i * invN), -1.0, 1.0) - lp) * smoothAlpha;
                buf[i] = (short)(Math.Tanh(lp * 1.15) * 25500.0);
            }
            return buf;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct WAVEFORMATEX { public ushort wFormatTag, nChannels; public uint nSamplesPerSec, nAvgBytesPerSec; public ushort nBlockAlign, wBitsPerSample, cbSize; }

        [StructLayout(LayoutKind.Sequential)]
        struct WAVEHDR { public IntPtr lpData; public uint dwBufferLength, dwBytesRecorded; public IntPtr dwUser; public uint dwFlags, dwLoops; public IntPtr lpNext, reserved; }

        [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr hwo, uint devId, ref WAVEFORMATEX fmt, IntPtr cb, IntPtr inst, uint flags);
        [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr hwo, ref WAVEHDR hdr, uint size);
        [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr hwo, ref WAVEHDR hdr, uint size);
        [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr hwo, ref WAVEHDR hdr, uint size);
        [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr hwo);
        [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr hwo);

        void AudioThreadLoop()
        {
            IntPtr hwo = IntPtr.Zero;
            byte[] playBuf = new byte[26000];
            GCHandle pinned = GCHandle.Alloc(playBuf, GCHandleType.Pinned);
            WAVEHDR hdr = new WAVEHDR();
            uint hdrSize = (uint)Marshal.SizeOf(typeof(WAVEHDR));
            bool headerPrepared = false;

            try
            {
                while (true)
                {
                    bool signaled = wakeEvent.WaitOne(hwo != IntPtr.Zero ? 3000 : Timeout.Infinite);
                    int cueIdx = -1, vol = 0;
                    bool stopNow = false;

                    lock (gate)
                    {
                        if (exiting) break;
                        stopNow = stopRequested; stopRequested = false;
                        vol = volumePercent;
                        if (!stopNow && vol > 0 && pendingCueIndex >= 0) { cueIdx = pendingCueIndex; pendingCueIndex = -1; }
                    }

                    if (!signaled || stopNow || vol <= 0) { CloseWave(ref hwo, ref hdr, hdrSize, ref headerPrepared); continue; }
                    if (cueIdx < 0) continue;

                    short[] clip = GetOrBuildClip(cueIdx);
                    if (clip == null || clip.Length == 0) continue;

                    double rate = cueIdx >= 12
                        ? (0.988 + jitterRng.NextDouble() * 0.024)
                        : (0.95 + jitterRng.NextDouble() * 0.10);
                    int outSamples = Math.Min((int)(clip.Length / rate), playBuf.Length >> 1);
                    double gain = vol * 0.01;
                    int lastIdx = clip.Length - 1;

                    for (int i = 0; i < outSamples; i++)
                    {
                        double srcPos = i * rate;
                        int i0 = (int)srcPos, i1 = i0 < lastIdx ? i0 + 1 : i0;
                        int v = (int)((clip[i0] + (clip[i1] - clip[i0]) * (srcPos - i0)) * gain);
                        if (v > 32767) v = 32767; else if (v < -32768) v = -32768;
                        int bi = i << 1;
                        playBuf[bi] = (byte)(v & 0xFF);
                        playBuf[bi + 1] = (byte)((v >> 8) & 0xFF);
                    }

                    try
                    {
                        if (hwo == IntPtr.Zero)
                        {
                            WAVEFORMATEX fmt = new WAVEFORMATEX { wFormatTag = 1, nChannels = 1, nSamplesPerSec = SampleRate, wBitsPerSample = 16, nBlockAlign = 2, nAvgBytesPerSec = SampleRate * 2 };
                            if (waveOutOpen(out hwo, 0xFFFFFFFFu, ref fmt, IntPtr.Zero, IntPtr.Zero, 0) != 0) { hwo = IntPtr.Zero; continue; }
                        }
                        else
                        {
                            waveOutReset(hwo);
                            if (headerPrepared) { waveOutUnprepareHeader(hwo, ref hdr, hdrSize); headerPrepared = false; }
                        }

                        hdr = new WAVEHDR { lpData = pinned.AddrOfPinnedObject(), dwBufferLength = (uint)(outSamples << 1) };
                        if (waveOutPrepareHeader(hwo, ref hdr, hdrSize) == 0)
                        {
                            headerPrepared = true;
                            waveOutWrite(hwo, ref hdr, hdrSize);
                        }
                    }
                    catch { CloseWave(ref hwo, ref hdr, hdrSize, ref headerPrepared); }
                }
            }
            finally
            {
                CloseWave(ref hwo, ref hdr, hdrSize, ref headerPrepared);
                if (pinned.IsAllocated) pinned.Free();
            }
        }

        static void CloseWave(ref IntPtr hwo, ref WAVEHDR hdr, uint hdrSize, ref bool prepared)
        {
            if (hwo == IntPtr.Zero) return;
            try { waveOutReset(hwo); } catch { }
            if (prepared) { try { waveOutUnprepareHeader(hwo, ref hdr, hdrSize); } catch { } prepared = false; }
            try { waveOutClose(hwo); } catch { }
            hwo = IntPtr.Zero;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (!silentMode)
            {
                lock (gate) { exiting = true; }
                wakeEvent.Set();
                if (worker != null && worker.IsAlive) worker.Join(500);
                wakeEvent.Dispose();
            }
        }
    }
}
