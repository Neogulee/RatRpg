namespace RatRpg.Unity
{
    /// <summary>
    /// A boolean that only flips after the raw reading has held the new value for <see cref="Hold"/> seconds
    /// (<see cref="HoldOff"/> for going back to false).
    /// Stops one-second ping-pong (e.g. "fullscreen app in front" ↔ "gone") from moving the window back and forth.
    /// No UnityEngine: time is passed in.
    /// </summary>
    public sealed class Debounced
    {
        public readonly float Hold, HoldOff;
        public bool Value { get; private set; }
        private bool _pending;
        private float _pendingSince = -1f;

        public Debounced(float holdSeconds, float holdOffSeconds = -1f) { Hold = holdSeconds; HoldOff = holdOffSeconds < 0 ? holdSeconds : holdOffSeconds; }

        /// <summary>Feed the raw reading; returns true on the update where <see cref="Value"/> flips.</summary>
        public bool Update(bool raw, float now)
        {
            if (raw == Value) { _pending = Value; _pendingSince = -1f; return false; }
            if (raw != _pending || _pendingSince < 0f) { _pending = raw; _pendingSince = now; }
            if (now - _pendingSince < (raw ? Hold : HoldOff)) return false;
            Value = raw;
            _pendingSince = -1f;
            return true;
        }
    }

    /// <summary>
    /// At most <see cref="Max"/> actions per <see cref="Window"/> seconds; past that, blocked for <see cref="Cooldown"/>
    /// seconds (a guard against window-move/resize loops we have not foreseen). Counts everything for the [perf] log.
    /// </summary>
    public sealed class RateLimit
    {
        public readonly int Max;
        public readonly float Window, Cooldown;
        public int Total { get; private set; }
        public int Blocked { get; private set; }
        private readonly float[] _times;
        private int _next, _count;
        private float _blockedUntil = -1f;

        public RateLimit(int max, float windowSeconds, float cooldownSeconds)
        {
            Max = max; Window = windowSeconds; Cooldown = cooldownSeconds;
            _times = new float[max];
        }

        /// <summary>True (and recorded) if the action may run now. The first refusal starts the cooldown.</summary>
        public bool Allow(float now)
        {
            if (now < _blockedUntil) { Blocked++; return false; }
            if (_count == Max && now - _times[_next] < Window)
            {
                _blockedUntil = now + Cooldown;
                Blocked++;
                return false;
            }
            _times[_next] = now;
            _next = (_next + 1) % Max;
            if (_count < Max) _count++;
            Total++;
            return true;
        }

        /// <summary>True from the refusal until the cooldown ends.</summary>
        public bool IsBlocked(float now) { return now < _blockedUntil; }

        public void ResetCounters() { Total = 0; Blocked = 0; }
    }
}
