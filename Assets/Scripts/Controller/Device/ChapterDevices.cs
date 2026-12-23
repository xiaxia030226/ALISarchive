using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    // 把触发结果用于移动与射程，解锁后刷新场景并保存。
    internal sealed class ChapterDevices
    {
        readonly PulseFX fx;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        readonly System.Action<string> tell;
        public ChapterDevices(PulseFX fx, BattleArena arena, PlayerModel combat, System.Action<string> tell)
        {
            this.fx = fx;
            this.arena = arena;
            this.combat = combat;
            this.tell = tell;
        }

        int Area => arena.room.index;

        Progress State => arena.Chapter.data;

        public void RefreshDevices()
        {
            foreach (var s in arena.room.stations)
                s.Refresh(Area, State);
        }

        // 进度是机关状态的依据，先写标记再刷新显示与碰撞，最后持久化。
        void Unlock(int bit)
        {
            State.gates |= 1 << bit;
            fx.Sound(4);
            RefreshDevices();
            arena.Chapter.Save();
            tell(bit >= 5 ? (State.BridgeOn ? "连廊电源已接通" : "电源已接通  1 / 2") : "通道开启，发现隐藏区域！");
        }

        public void PowerNearby()
        {
            if (DeviceTriggers.Pulse(arena.room, State, arena.Pos, combat.PulseRadius))
                Unlock(4);
        }

        public void MoveInRoom(Vector3 step)
        {
            if (DeviceTriggers.Dash(arena.room, State, arena.Pos, step, combat.dodge))
                Unlock(1);
            arena.SetPosition(arena.room.Slide(arena.Pos, step));
        }

        public float ShotDistance(Vector3 start, Vector3 dir, bool strong)
        {
            float length = LineOfSight.ShotLimit(arena.room, start, dir);
            for (int i = 0; i < arena.room.stations.Count; i++)
            {
                var s = arena.room.stations[i];
                if (!DeviceTriggers.Shoot(s, Area, start, dir, length, out float t)) continue;
                if (s.type == Device.Switch)
                    Unlock(s.id);
                else if (strong)
                    Unlock(3);
                else
                    tell("按住右键直到准星变黄，再松开击碎隔板。");
                length = Max(.08f, t);
            }

            return length;
        }
    }
}
