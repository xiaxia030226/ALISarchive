using UnityEngine;

namespace SkyDeck
{
    // 判断从起点看不看得见目标，以及武器最远碰到哪堵墙。
    internal static class LineOfSight
    {
        public static bool Visible(RoomModel room, Vector3 from, Vector3 to, float radius)
        {
            var line = BattleMath.Flat(to - from);
            if (line.sqrMagnitude > radius * radius) return false;
            if (room == null) return true;
            float length = line.magnitude;
            if (length < .001f) return true;
            var dir = line / length;
            for (float t = .1f; t < length; t += .1f)
                if (room.Solid(from + t * dir, 0)) return false;
            return true;
        }

        public static float ShotLimit(RoomModel room, Vector3 start, Vector3 dir)
        {
            // Sample behind the muzzle as well so that thin walls block point-blank shots.
            for (float t = -1.1f; t < 26; t += .09f)
                if (room.Solid(start + dir * t, 0)) return Mathf.Max(.08f, t);
            return 26;
        }
    }
}
