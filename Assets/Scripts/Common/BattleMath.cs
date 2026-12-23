using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    // 把攻击投到地面，用沿线和横向距离判定，限制训练场位置。
    internal static class BattleMath
    {
        public static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        public static Vector3 Constrain(Vector3 p) => new Vector3(Clamp(p.x, -14.5f, 14.5f), p.y, Clamp(p.z, -5.23f, 5.23f));
        public static bool InLane(Vector3 point, Vector3 start, Vector3 dir, float length, float width, float behind = 0)
        {
            var offset = Flat(point - start);
            float t = Vector3.Dot(offset, dir);
            return t >= -behind && t <= length && (offset - t * dir).sqrMagnitude <= width * width;
        }
    }
}
