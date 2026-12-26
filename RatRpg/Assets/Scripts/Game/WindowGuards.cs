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
    /// seconds (a guard against window-move/resize loops we have not foreseen). A first refusal can be shorter
    /// (<see cref="FirstCooldown"/>): waking up in a dock moves the work area several times in a few seconds and is no loop;
    /// being refused again within a cooldown of the last pause is. Counts everything for the [perf] log.
    /// </summary>
    public sealed class RateLimit
    {
        public readonly int Max;
        public readonly float Window, Cooldown, FirstCooldown;
        /// <summary>Length of the latest pause.</summary>
        public float Pause { get; private set; }
        public int Total { get; private set; }
        public int Blocked { get; private set; }
        private readonly float[] _times;
        private int _next, _count;
        private float _blockedUntil = -1f;

        public RateLimit(int max, float windowSeconds, float cooldownSeconds, float firstCooldownSeconds = -1f)
        {
            Max = max; Window = windowSeconds; Cooldown = cooldownSeconds;
            FirstCooldown = firstCooldownSeconds < 0f ? cooldownSeconds : firstCooldownSeconds;
            _times = new float[max];
        }

        /// <summary>True (and recorded) if the action may run now. The first refusal starts the cooldown.</summary>
        public bool Allow(float now)
        {
            if (now < _blockedUntil) { Blocked++; return false; }
            if (_count == Max && now - _times[_next] < Window)
            {
                Pause = _blockedUntil < 0f || now - _blockedUntil >= Cooldown ? FirstCooldown : Cooldown;
                _blockedUntil = now + Pause;
                _count = 0; // a clean slate after the pause: what was held back must get through then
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
