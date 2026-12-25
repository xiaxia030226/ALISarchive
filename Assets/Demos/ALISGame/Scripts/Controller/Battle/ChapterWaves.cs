using UnityEngine;
using static SkyDeck.EnemyKind;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    // 按房间机型表分组，在活动列表清空后处理间隔、下一组或清场。
    internal sealed class ChapterWaves
    {
        readonly BattleArena arena;
        readonly Encounters encounters;
        public ChapterWaves(BattleArena arena, Encounters encounters, WaveModel state)
        {
            this.arena = arena;
            this.encounters = encounters;
            this.state = state;
        }

        int Area => arena.room.index;

        Progress State => arena.Chapter.data;
        readonly WaveModel state;
        public void Enter(int resume = 0)
        {
            state.Batch = 0;
            state.Groups = Groups;
            state.Delay = 0;
            encounters.boss.Reset();
            if (resume > 0)
            {
                state.Batch = resume - 1;
                arena.State.wave = state.Batch + 1;
                return;
            }
            if (Area == Sector.Trial || !State.Clear(Area))
                SpawnGroup();
        }

        public bool JustCleared(float dt)
        {
            if (arena.enemies.Count != 0 || (Area != Sector.Trial && State.Clear(Area)))
                return false;
            // 挑战最后一组直接结算，避免额外等待吞掉剩余挑战时间。
            if (Area == Sector.Trial && state.Batch == Groups - 1)
            {
                arena.ClearRounds();
                State.cleared |= 1 << Area;
                return true;
            }
            // 第一次确认场上没有敌人时开始等待，召唤出的增援也算在内。
            if (state.Delay <= 0)
            {
                state.Delay = 1.25f;
                arena.ClearRounds();
            }

            state.Delay -= dt;
            if (state.Delay > 0)
                return false;
            state.Batch++;
            if (state.Batch < Groups)
            {
                SpawnGroup();
                return false;
            }

            State.cleared |= 1 << Area;
            return true;
        }

        // One row per Sector index. Each group contains up to three enemies.
        internal static readonly EnemyKind[][] Patrols =
        {
            System.Array.Empty<EnemyKind>(),
            new[] { Scout, Scout, Scout, Guard, Scout, Scout },
            new[] { Scout, Guard, Scout, Mine, Guard, Mine, Marksman, Medic, Guard },
            new[] { Mine, Scout, Mine, Bulwark, Mortar, Mine },
            new[] { Marksman, Scout, Mine, Turret, Guard, Marksman, Mine, Phantom, Guard },
            System.Array.Empty<EnemyKind>(),
            new[] { Sentinel },
            System.Array.Empty<EnemyKind>(),
            new[] { Bulwark, Medic, Mortar, Phantom, Turret, Carrier, Scout, Elite, Guard }
        };

        public static int GroupsIn(int area) => (Patrols[area].Length + 2) / 3;
        public int Groups => GroupsIn(Area);

        void SpawnGroup()
        {
            arena.State.wave = Min(3, state.Batch + 1);
            var list = Patrols[Area];
            if (list.Length == 0)
            {
                State.cleared |= 1 << Area;
                return;
            }

            for (int i = state.Batch * 3; i < Min(state.Batch * 3 + 3, list.Length); i++)
            {
                float x = arena.Pos.x < 0 ? 1 : -1;
                var p = new Vector3(x * (i % 3 == 1 ? 7 : 3), .9f, (i % 3 - 1) * 3.3f);
                if (list[i] == Sentinel)
                    p = new Vector3(4, 1.28f, 0);
                if (arena.room.Solid(p, .55f))
                    p.z = 0;
                encounters.SpawnEnemy(list[i], p, i);
            }
        }
    }
}
