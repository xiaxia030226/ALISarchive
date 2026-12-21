using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    internal sealed class TrainingFlow : IBattleMode
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly CombatSkills combat;
        readonly Encounters encounters;
        readonly BattleCamera camera;
        public TrainingFlow(DeckBattle scene, BattleArena arena, CombatSkills combat, Encounters encounters, BattleCamera camera)
        {
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            this.encounters = encounters;
            this.camera = camera;
        }

        public const int Waves = 3;
        public float banner, rest;
        public bool AllowSword => arena.wave < Waves || rest <= 0;

        public void Move(Vector3 step) => scene.player.transform.position = Constrain(arena.Pos + step);
        public void Pulse()
        {
        }

        public float ShotDistance(Vector3 origin, Vector3 direction, bool strong) => 26;
        public void Begin()
        {
            arena.EmptyArena();
            combat.BindLoadout(null);
            combat.ResetCombat(true);
            combat.ResetTimers(true);
            arena.kills = arena.wave = 0;
            arena.elapsed = arena.clock = rest = 0;
            arena.finished = arena.paused = arena.started = false;
            scene.player.transform.SetPositionAndRotation(new Vector3(-3.5f, 0, 0), Quaternion.Euler(0, 145, 0));
            combat.look = scene.player.transform.forward;
            scene.player.ResetPose();
            camera.Reset(2.6f);
            NextWave();
        }

        public bool HandleInput()
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                Begin();
                return true;
            }

            if (!arena.finished && Input.GetKeyDown(KeyCode.Escape))
                arena.paused = !arena.paused;
            return false;
        }

        public void Tick(float dt)
        {
            banner -= dt;
            encounters.Tick(dt);
            if (arena.finished)
                return;
            if (arena.enemies.Count == 0)
            {
                if (rest <= 0)
                {
                    arena.ClearRounds();
                    rest = arena.wave == Waves ? .62f : 1.85f;
                    if (arena.wave < Waves)
                        combat.hp = Min(100, combat.hp + 20);
                    scene.fx.Sound(4);
                }

                rest -= dt;
                if (rest <= 0)
                {
                    if (arena.wave == Waves)
                        arena.finished = true;
                    else
                        NextWave();
                }
            }
        }

        void NextWave()
        {
            arena.wave++;
            banner = 1.7f;
            int n = 2 + arena.wave;
            for (int i = 0; i < n; i++)
            {
                bool heavy = i == n - 1 || (arena.wave == 3 && i == 1);
                var point = arena.wave == 1 ? new Vector3(2.1f + i * 1.88f, .9f, new[] { 2.8f, -2.7f, .2f }[i]) : arena.Pos + Quaternion.Euler(0, 360f * i / n + arena.wave * 16, 0) * new Vector3(0, .9f, 7.8f);
                point = Constrain(point);
                if (Flat(point - arena.Pos).magnitude < 3)
                    point = Constrain(arena.Pos + new Vector3(arena.Pos.x > 0 ? -7 : 7, .9f, 1.6f * (i - 2)));
                int life = heavy ? scene.balance.trainingGuard : scene.balance.trainingScout;
                var kind = heavy ? EnemyKind.Guard : EnemyKind.Scout;
                arena.enemies.Add(new Enemy(heavy ? scene.guard : scene.scout, kind, point, arena.Pos, life, 2 + i * .61f, i * 2.4f));
                scene.fx.Ring(Flat(point) + Vector3.up * .04f, 1.1f, PulseFX.Coral, .6f);
            }
        }
    }
}
