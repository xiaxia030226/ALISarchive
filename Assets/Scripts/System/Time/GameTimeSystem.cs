using UnityEngine;

namespace SkyDeck
{
    // 选速度、推进累计时钟，处理慢动作覆盖及重置。
    internal readonly struct FrameTime
    {
        public readonly float Real, Active, Combat;
        public float UI => Real;

        public FrameTime(float real, bool running, float scale)
        {
            Real = real;
            // 单帧最多补算 50 毫秒，减少卡顿后一次跨过薄墙或预警窗口的风险。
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
            // 必杀前摇优先，倍率不相乘。慢动作本身仍按有效时间到期。
            float scale = casting ? .18f : SlowRemaining > 0 ? .32f : 1;
            var frame = new FrameTime(real, running, scale);
            SlowRemaining = Mathf.Max(0, SlowRemaining - frame.Active);
            Clock += frame.Combat;
            if (countPlayTime) Elapsed += frame.Active;
            return frame;
        }

        // 重叠请求只延长到较晚的结束时刻，连续击杀不会无限累加时长。
        public void SlowFor(float seconds) => SlowRemaining = Mathf.Max(SlowRemaining, seconds);
        public void ClearSlow() => SlowRemaining = 0;
        public void ResetElapsed() => Elapsed = 0;
        public void Restart() => Clock = Elapsed = SlowRemaining = 0;
    }
}
