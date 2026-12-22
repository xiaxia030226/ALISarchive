using UnityEngine;

namespace SkyDeck
{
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
