using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    internal static class DeviceTriggers
    {
        public static bool Pulse(RoomModel room, Progress state, Vector3 pos, float range) =>
            room.index == 4 && !state.Has(4, state.gates) &&
            Vector3.Distance(pos, new Vector3(0, 0, room.limits.y)) < range;

        public static bool Dash(RoomModel room, Progress state, Vector3 pos, Vector3 step, float remaining) =>
            room.index == 1 && state.dash && remaining > 0 && step.z > 0 && Abs(pos.x) < 2.15f &&
            pos.z + step.z > room.limits.y - 1.2f && !state.GridOpen;

        public static bool Shoot(DeviceModel device, int area, Vector3 start, Vector3 dir, float limit, out float along)
        {
            along = 0;
            if (!device.Active || (device.type != Device.Switch && !(area == 3 && device.type == Device.Barrier)))
                return false;
            var delta = Flat(device.Point - start);
            along = Vector3.Dot(delta, dir);
            if (along < -1.15f || along > limit + .52f) return false;
            return (delta - dir * along).magnitude <= (device.type == Device.Switch ? .65f : 2.1f);
        }

        public static DeviceModel Nearest(RoomModel room, Vector3 player, System.Action<DeviceModel> updateBeam)
        {
            DeviceModel near = null;
            float best = 1.92f;
            for (int i = 0; i < room.stations.Count; i++)
            {
                var s = room.stations[i];
                if (!s.Active) continue;
                if (s.type == Device.Beam)
                {
                    updateBeam(s);
                    continue;
                }
                if (s.type == Device.Switch) continue;
                float distance = Vector3.Distance(player, s.Point);
                if (distance >= best) continue;
                near = s;
                best = distance;
            }
            return near;
        }
    }
}
