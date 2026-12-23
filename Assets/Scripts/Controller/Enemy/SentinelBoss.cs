using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    // 选择首领招式，处理转阶段、召唤、冲锋、扫射和核心暴露。
    internal sealed class SentinelBoss
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        readonly EnemyAttacks projectiles;
        readonly System.Action<EnemyKind, Vector3, int> spawnEnemy;
        public event System.Action<int> StageChanged;
        public SentinelBoss(DeckBattle scene, BattleArena arena, PlayerModel combat, EnemyAttacks projectiles, System.Action<EnemyKind, Vector3, int> spawnEnemy)
        {
            this.spawnEnemy = spawnEnemy;
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            this.projectiles = projectiles;
        }

        public readonly BossModel State = new BossModel();
        public void Reset() => State.Reset();

        void Sweep(Enemy e, float dt)
        {
            State.sweep -= dt;
            var dir = Quaternion.Euler(0, 110 * (.5f - State.sweep / scene.balance.sweepDuration), 0) * State.sweepOrigin;
            var p = e.Position;
            e.Rotation = Quaternion.LookRotation(dir);
            float length = 0;
            while (length < 26 && !arena.room.Solid(p + dir * length, .05f))
                length += .2f;
            scene.fx.Ray(p, p + dir * length, .22f, PulseFX.Coral, .07f);
            // 一次扫射只能奖励一次闪避，剩余部分依旧可以造成伤害。
            if (State.sweepDodged)
            {
                if (InLane(arena.Pos, p, dir, length, .41f))
                    combat.Hurt(scene.balance.sweepDamage);
            }
            else
            {
                bool eligible = combat.evadeWindow > 0;
                combat.BeamThreat(arena.Pos, p, dir, length, .41f, scene.balance.sweepDamage);
                if (eligible && combat.evadeWindow == 0)
                    State.sweepDodged = true;
            }

            if (State.sweep <= 0)
                e.wind = scene.balance.sweepRecovery;
        }

        public void Tick(Enemy e, float dt)
        {
            arena.View(e).projection.Tick(e, arena, dt);
            var p = e.Position;
            float life = (float)e.hp / e.max;
            // Keep the machinery clear of the player after it lunges.
            if (e.rush <= 0)
            {
                var separation = Flat(p - arena.Pos);
                if (separation.magnitude < 2.5f)
                {
                    p += separation.normalized * Min(2.5f - separation.magnitude, dt * 7);
                    p.x = Clamp(p.x, -10.25f, 10.25f);
                    p.z = Clamp(p.z, -4.5f, 4.5f);
                    e.Position = p;
                }
            }

            int next = scene.balance.BossStage(life);
            // 按当前生命直接选阶段，转阶段时清弹并重新安排第一招。
            if (State.stage != next)
            {
                State.stage = next;
                State.cycles = 0;
                e.rush = e.wind = 0;
                e.timer = 1.65f;
                arena.ClearRounds();
                scene.fx.Sound(3);
                scene.fx.Ring(Flat(p) + Vector3.up * .09f, 3.4f, PulseFX.Coral);
                if (State.stage == 2)
                {
                    spawnEnemy(EnemyKind.Scout, new Vector3(-5, .93f, 4), 1);
                    spawnEnemy(EnemyKind.Scout, new Vector3(5, .93f, -4), 2);
                }

                StageChanged?.Invoke(State.stage);
            }

            e.hit -= dt;
            if (arena.View(e).rig)
                arena.View(e).rig.Animate(arena.clock, e.phase, e.timer, e.Flash, e.wind, State.stage, e.rush > 0, State.sweep > 0, dt);
            // 扫射、恢复与冲锋各自独占更新，普通攻击倒计时在这些阶段暂停。
            if (State.sweep > 0)
            {
                Sweep(e, dt);
                return;
            }

            if (e.wind > 0)
            {
                e.wind -= dt;
                arena.View(e).t.localScale = arena.Chapter.sentinel.transform.localScale * (1 + .037f * Sin(arena.clock * 23));
                return;
            }

            arena.View(e).t.localScale = arena.Chapter.sentinel.transform.localScale;
            if (e.rush > 0)
            {
                e.rush -= dt;
                e.Position = arena.room.Slide(p, e.aim * dt * scene.balance.rushSpeed);
                combat.Threat(Flat(e.Position - arena.Pos).magnitude < 1.8f, Flat(e.Position - combat.evadeOrigin).magnitude < 1.8f, scene.balance.rushDamage);
                if (e.rush <= 0)
                    e.wind = scene.balance.rushRecovery;
                return;
            }

            e.timer -= dt;
            if (e.timer > .82f)
            {
                Vector3 target = Flat(arena.Pos - p);
                if (target.sqrMagnitude > .01f)
                    e.aim = target.normalized;
                e.Position = arena.room.Slide(p, (e.aim * Clamp(target.magnitude - 6, -1.35f, 1.52f) - .18f * Flat(p)) * dt);
                e.Rotation = Quaternion.LookRotation(e.aim);
            }

            if (e.timer > 0)
                return;
            State.cycles++;
            if (arena.View(e).rig)
                arena.View(e).rig.Fire(arena.clock);
            e.timer = Max(.1f, scene.balance.attackInterval - State.stage * scene.balance.stageAcceleration);
            if (State.stage == 2 && State.cycles % 2 == 1)
            {
                e.rush = scene.balance.rushDuration;
                scene.fx.Sound(3);
                return;
            }

            if (State.stage == 3)
            {
                int count = scene.balance.barrageCount;
                for (int i = 0; i < count; i++)
                    projectiles.Pellet(p, Quaternion.Euler(0, 360f * i / count + State.cycles * 13, 0) * Vector3.forward, 3.7f);
                if (State.cycles % 2 == 0)
                {
                    State.sweep = scene.balance.sweepDuration;
                    State.sweepDodged = false;
                    State.sweepOrigin = e.aim;
                    scene.fx.Sound(1);
                }

                return;
            }

            if (State.cycles % 2 == 0)
                projectiles.Laser(e, .36f);
            else
                for (int i = -1; i <= 1; i++)
                    projectiles.Pellet(p, Quaternion.Euler(0, i * 17, 0) * e.aim, 5);
        }
    }
}
