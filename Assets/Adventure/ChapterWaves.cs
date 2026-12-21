using UnityEngine;
using static SkyDeck.EnemyKind;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    internal sealed class ChapterWaves
    {
        readonly BattleArena arena;
        readonly Encounters encounters;
        public ChapterWaves(BattleArena arena, Encounters encounters)
        {
            this.arena = arena;
            this.encounters = encounters;
        }

        int Area => arena.room.index;

        Progress State => arena.Chapter.data;
        public int batch { get; private set; }

        float encounter;
        public void Enter()
        {
            batch = 0;
            encounter = 0;
            encounters.boss.Reset();
            if (Area == Sector.Trial || !State.Clear(Area))
                SpawnGroup();
        }

        public bool JustCleared(float dt)
        {
            if (arena.enemies.Count != 0 || (Area != Sector.Trial && State.Clear(Area)))
                return false;
            if (Area == Sector.Trial && batch == Groups - 1)
            {
                arena.ClearRounds();
                State.cleared |= 1 << Area;
                return true;
            }
            if (encounter <= 0)
            {
                encounter = 1.25f;
                arena.ClearRounds();
            }

            encounter -= dt;
            if (encounter > 0)
                return false;
            batch++;
            if (batch < Groups)
            {
                SpawnGroup();
                return false;
            }

            State.cleared |= 1 << Area;
            return true;
        }

        // One row per Sector index. Each group contains up to three enemies.
        static readonly EnemyKind[][] Patrols =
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

        public int Groups => (Patrols[Area].Length + 2) / 3;

        void SpawnGroup()
        {
            arena.wave = Min(3, batch + 1);
            var list = Patrols[Area];
            if (list.Length == 0)
            {
                State.cleared |= 1 << Area;
                return;
            }

            for (int i = batch * 3; i < Min(batch * 3 + 3, list.Length); i++)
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
