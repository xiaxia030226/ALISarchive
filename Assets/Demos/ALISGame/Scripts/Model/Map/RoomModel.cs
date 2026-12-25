using UnityEngine;
using System.Collections.Generic;

namespace SkyDeck
{
    // 处理附属空间、墙和未解锁屏障，分小步沿两轴移动。
    internal sealed class RoomModel
    {
        public int index;
        public Campus campus;
        public readonly Vector2 limits;
        public readonly IReadOnlyList<Rect> walls;
        public readonly IReadOnlyList<DeviceModel> stations;
        public bool Annex => HasAnnex(index);
        public static bool HasAnnex(int area) => area == 1 || area == 3 || area == 4;

        public RoomModel(int index, Vector2 limits, IReadOnlyList<Rect> walls, IReadOnlyList<DeviceModel> stations)
        {
            this.index = index;
            this.limits = limits;
            this.walls = walls;
            this.stations = stations;
        }

        public bool Solid(Vector3 p, float radius)
        {
            if (campus && campus.Blocked(p,radius)) return true;
            if (Mathf.Abs(p.x) > limits.x - radius || p.z < -limits.y + radius) return true;
            if (p.z > limits.y - radius && (!Annex || Mathf.Abs(p.x) > 2.45f - radius || p.z > limits.y + 4 - radius))
                return true;
            for (int i = 0; i < walls.Count; i++)
            {
                var w = walls[i];
                if (p.x > w.xMin - radius && p.x < w.xMax + radius &&
                    p.z > w.yMin - radius && p.z < w.yMax + radius) return true;
            }
            for (int i = 0; i < stations.Count; i++)
            {
                var s = stations[i];
                if (s.type == Device.Barrier && s.Active && Mathf.Abs(p.z - s.Point.z) < .13f + radius &&
                    Mathf.Abs(p.x) < 2.6f) return true;
            }
            return false;
        }

        public Vector3 Slide(Vector3 p, Vector3 step)
        {
            // 把高速冲刺拆成短步，逐轴检查。单轴受阻时仍能沿墙滑动。
            int count = Mathf.Max(1, Mathf.CeilToInt(step.magnitude / .18f));
            step /= count;
            while (count-- > 0)
            {
                if (!Solid(p + Vector3.right * step.x, .35f)) p.x += step.x;
                if (!Solid(p + Vector3.forward * step.z, .35f)) p.z += step.z;
            }
            return p;
        }
    }
}
