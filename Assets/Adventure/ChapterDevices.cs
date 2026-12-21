using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    internal sealed class ChapterDevices
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly CombatSkills combat;
        readonly System.Action<string> tell;
        public ChapterDevices(DeckBattle scene, BattleArena arena, CombatSkills combat, System.Action<string> tell)
        {
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            this.tell = tell;
        }

        int Area => arena.room.index;

        Progress State => arena.Chapter.data;

        public void RefreshDevices()
        {
            foreach (var s in arena.room.stations)
            {
                bool show = true;
                switch (s.type)
                {
                    case Device.Cache:
                        show = !State.Has(s.id, State.found);
                        break;
                    case Device.Switch:
                        show = !State.Has(s.id, State.gates);
                        break;
                    case Device.Barrier:
                        show = !State.Has(Area, State.gates);
                        break;
                    case Device.Core:
                        show = State.won && !State.dash;
                        break;
                    case Device.Lift:
                        show = State.won;
                        break;
                    case Device.Archive:
                        show = !State.HasPower;
                        break;
                }

                s.model.gameObject.SetActive(show);
            }
        }

        public string Lock(Station s) => State.LockReason(Area, s.type, s.id);
        void Unlock(int bit)
        {
            State.gates |= 1 << bit;
            scene.fx.Sound(4);
            RefreshDevices();
            arena.Chapter.Save();
            tell(bit >= 5 ? (State.BridgeOn ? "连廊电源已接通" : "电源已接通  1 / 2") : "通道开启，发现隐藏区域！");
        }

        public void PowerNearby()
        {
            if (Area == 4 && !State.Has(4, State.gates) && Vector3.Distance(arena.Pos, new Vector3(0, 0, arena.room.limits.y)) < combat.PulseRadius)
                Unlock(4);
        }

        public void MoveInRoom(Vector3 step)
        {
            if (Area == 1 && State.dash && combat.dodge > 0 && step.z > 0 && Abs(arena.Pos.x) < 2.15f && arena.Pos.z + step.z > arena.room.limits.y - 1.2f && !State.GridOpen)
                Unlock(1);
            scene.player.transform.position = arena.room.Slide(arena.Pos, step);
        }

        public float ShotDistance(Vector3 start, Vector3 dir, bool strong)
        {
            // Begin just behind the muzzle so close targets and thin barriers still block a shot.
            float length = 26;
            for (float t = -1.1f; t < 26; t += .09f)
                if (arena.room.Solid(start + dir * t, 0))
                {
                    length = Max(.08f, t);
                    break;
                }

            foreach (var s in arena.room.stations)
            {
                if (!s.model.gameObject.activeSelf)
                    continue;
                if (s.type != Device.Switch && !(Area == 3 && s.type == Device.Barrier))
                    continue;
                var delta = Flat(s.Point - start);
                float t = Vector3.Dot(delta, dir);
                if (t < -1.15f || t > length + .52f)
                    continue;
                if ((delta - dir * t).magnitude > (s.type == Device.Switch ? .65f : 2.1f))
                    continue;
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
