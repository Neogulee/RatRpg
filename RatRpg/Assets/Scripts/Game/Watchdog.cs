using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace RatRpg.Unity
{
    /// <summary>
    /// Says where the main thread is stuck, while it is stuck (playtest P0: a minute of "not responding" and an empty log).
    /// The main thread calls <see cref="Beat"/> every frame and leaves a footprint in <see cref="Phase"/>; a background
    /// thread looks once a second and appends to hitch.log when the beat is old. That thread also times its own sleep: if it
    /// was held up too, the whole process or PC stood still and no game code is to blame. No UnityEngine.
    /// </summary>
    public static class Watchdog
    {
        /// <summary>What the main thread is doing (or what it last did, if it is Unity's turn).</summary>
        public static volatile string Phase = "startup";
        /// <summary>Focus, minimized, zone...: set by the main thread now and then, printed with each line.</summary>
        public static volatile string Context = "";
        /// <summary>Phase seen during the latest stall (null = none since start).</summary>
        public static volatile string LastStall;

        private static long _beat;
        private static volatile bool _stop;
        private static Thread _thread;
        private static string _path;

        public enum Verdict { Fine, MainThreadStuck, EverythingStuck }

        /// <summary>Report at 3, 10, 30 and 60 s, then every minute.</summary>
        public static double NextReport(double reported)
        {
            return reported < 3 ? 3 : reported < 10 ? 10 : reported < 30 ? 30 : reported < 60 ? 60 : (Math.Floor(reported / 60) + 1) * 60;
        }

        /// <param name="beatAge">Seconds since the main thread's last frame.</param>
        /// <param name="ownGap">Seconds this one-second sleep really took.</param>
        /// <param name="reported">Beat age at the last report of this stall (0 = none yet).</param>
        public static Verdict Judge(double beatAge, double ownGap, double reported)
        {
            if (ownGap >= 5) return Verdict.EverythingStuck;
            return beatAge >= NextReport(reported) ? Verdict.MainThreadStuck : Verdict.Fine;
        }

        public static void Beat() { Interlocked.Exchange(ref _beat, Stopwatch.GetTimestamp()); }

        public static void Start(string dir)
        {
            if (_thread != null) return;
            _path = Path.Combine(dir, "hitch.log");
            try { if (File.Exists(_path) && new FileInfo(_path).Length > 200000) File.Delete(_path); } catch (Exception) { }
            Beat();
            _stop = false;
            _thread = new Thread(Loop) { IsBackground = true, Name = "watchdog" };
            _thread.Start();
        }

        public static void Stop() { _stop = true; }

        private static double Since(long ticks) { return (Stopwatch.GetTimestamp() - ticks) / (double)Stopwatch.Frequency; }

        private static void Loop()
        {
            double reported = 0;
            string at = null;
            while (!_stop)
            {
                long slept = Stopwatch.GetTimestamp();
                Thread.Sleep(1000);
                if (_stop) return;
                double gap = Since(slept), age = Since(Interlocked.Read(ref _beat));
                switch (Judge(age, gap, reported))
                {
                    case Verdict.EverythingStuck:
                        Write("the watchdog itself stood still for " + gap.ToString("0") + "s: the whole process or PC was frozen (sleep, disk, memory), not game code");
                        break;
                    case Verdict.MainThreadStuck:
                        at = LastStall = Phase;
                        Write("main thread stuck for " + age.ToString("0") + "s in \"" + at + "\"");
                        reported = age;
                        break;
                    default:
                        if (reported > 0 && age < 3) { Write("moving again (was in \"" + at + "\" for at least " + reported.ToString("0") + "s)"); reported = 0; }
                        break;
                }
            }
        }

        private static void Write(string line)
        {
            try { File.AppendAllText(_path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + line + "; " + Context + "\n"); }
            catch (Exception) { } // the disk may be what is stuck
        }
    }
}
