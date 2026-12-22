using UnityEngine;

namespace SkyDeck
{
    internal readonly struct FrameTime
    {
        public readonly float Real, Active, Combat;
        public float UI => Real;

        public FrameTime(float real, bool running, float scale)
        {
            Real = real;
            Active = running ? Mathf.Min(real, .05f) : 0;
            Combat = Active * scale;
        }
    }

    internal sealed class GameTimeSystem
    {
        public float Clock { get; private set; }
        public float Elapsed { get; private set; }
        public float SlowRemaining { get; private set; }

        // Sample once before gameplay. A new dodge or cast affects the next frame.
        public FrameTime Advance(float real, bool running, bool casting, bool countPlayTime)
        {
            float scale = casting ? .18f : SlowRemaining > 0 ? .32f : 1;
            var frame = new FrameTime(real, running, scale);
            SlowRemaining = Mathf.Max(0, SlowRemaining - frame.Active);
            Clock += frame.Combat;
            if (countPlayTime) Elapsed += frame.Active;
            return frame;
        }

        public void SlowFor(float seconds) => SlowRemaining = Mathf.Max(SlowRemaining, seconds);
        public void ClearSlow() => SlowRemaining = 0;
        public void ResetElapsed() => Elapsed = 0;
        public void Restart() => Clock = Elapsed = SlowRemaining = 0;
    }
}
