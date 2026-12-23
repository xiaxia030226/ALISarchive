using UnityEngine;

namespace SkyDeck
{
    // 保存阶段、轮次、扫射起点、剩余时长和本轮闪避记录。
    internal sealed class BossModel
    {
        public int stage = 1;
        public int cycles;
        public float sweep;
        public bool sweepDodged;
        public Vector3 sweepOrigin;

        public void Reset()
        {
            stage = 1;
            cycles = 0;
            sweep = 0;
            sweepDodged = false;
        }
    }
}
