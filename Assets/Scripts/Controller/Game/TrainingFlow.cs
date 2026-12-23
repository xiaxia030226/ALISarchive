using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    // 放置训练起点，生成三波敌人，恢复生命并处理训练结束。
    internal sealed class TrainingFlow : IBattleMode
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        readonly Encounters encounters;
        readonly BattleCamera camera;
        public TrainingFlow(DeckBattle scene, BattleArena arena, PlayerModel combat, Encounters encounters, BattleCamera camera)
        {
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            this.encounters = encounters;
            this.camera = camera;
        }

        public readonly TrainingModel Training = new TrainingModel();
        public bool AllowSword => arena.State.wave < TrainingModel.Waves || Training.rest <= 0;

        public void Move(Vector3 step) => arena.SetPosition(Constrain(arena.Pos + step));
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
            arena.State.kills = arena.State.wave = 0;
            arena.Time.Restart();
            Training.rest = 0;
            arena.State.finished = arena.State.paused = arena.State.started = false;
            arena.SetPosition(new Vector3(-3.5f, 0, 0));
            scene.player.transform.rotation = Quaternion.Euler(0, 145, 0);
            combat.look = scene.player.transform.forward;
            scene.player.ResetPose();
            camera.Reset(2.6f);
            NextWave();
        }

        public bool HandleInput(in GameInput input)
        {
            if (input.Retry)
            {
                Begin();
                return true;
            }

            if (!arena.State.finished && input.Pause)
                arena.State.paused = !arena.State.paused;
            return false;
        }

        public void Tick(float dt)
        {
            Training.banner -= dt;
            encounters.Tick(dt);
            if (arena.State.finished)
                return;
            if (arena.enemies.Count == 0)
            {
                // 只有刚清场时清弹和回血一次，后续空场帧只递减休息时间。
                if (Training.rest <= 0)
                {
                    arena.ClearRounds();
                    Training.rest = arena.State.wave == TrainingModel.Waves ? .62f : 1.85f;
                    if (arena.State.wave < TrainingModel.Waves)
                        combat.Health.hp = Min(100, combat.Health.hp + 20);
                    scene.fx.Sound(4);
                }

                Training.rest -= dt;
                if (Training.rest <= 0)
                {
                    if (arena.State.wave == TrainingModel.Waves)
                        arena.State.finished = true;
                    else
                        NextWave();
                }
            }
        }

        void NextWave()
        {
            arena.State.wave++;
            Training.banner = 1.7f;
            int n = 2 + arena.State.wave;
            for (int i = 0; i < n; i++)
            {
                bool heavy = i == n - 1 || (arena.State.wave == 3 && i == 1);
                var point = arena.State.wave == 1 ? new Vector3(2.1f + i * 1.88f, .9f, new[] { 2.8f, -2.7f, .2f }[i]) : arena.Pos + Quaternion.Euler(0, 360f * i / n + arena.State.wave * 16, 0) * new Vector3(0, .9f, 7.8f);
                point = Constrain(point);
                if (Flat(point - arena.Pos).magnitude < 3)
                    point = Constrain(arena.Pos + new Vector3(arena.Pos.x > 0 ? -7 : 7, .9f, 1.6f * (i - 2)));
                int life = heavy ? scene.balance.trainingGuard : scene.balance.trainingScout;
                var kind = heavy ? EnemyKind.Guard : EnemyKind.Scout;
                arena.Spawn(heavy ? scene.guard : scene.scout, new Enemy(kind, point, arena.Pos, life, 2 + i * .61f, i * 2.4f));
                scene.fx.Ring(Flat(point) + Vector3.up * .04f, 1.1f, PulseFX.Coral, .6f);
            }
        }
    }
}
