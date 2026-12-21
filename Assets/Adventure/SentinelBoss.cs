using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    internal sealed class SentinelBoss
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly CombatSkills combat;
        readonly EnemyAttacks projectiles;
        readonly System.Action<EnemyKind, Vector3, int> spawnEnemy;
        public event System.Action<int> StageChanged;
        public SentinelBoss(DeckBattle scene, BattleArena arena, CombatSkills combat, EnemyAttacks projectiles, System.Action<EnemyKind, Vector3, int> spawnEnemy)
        {
            this.spawnEnemy = spawnEnemy;
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            this.projectiles = projectiles;
        }

        public int stage { get; private set; } = 1;

        int cycles;
        public void Reset()
        {
            stage = 1;
            cycles = 0;
            sweep = 0;
            sweepDodged = false;
        }

        public float sweep { get; private set; }

        bool sweepDodged;
        Vector3 sweepOrigin;
        void Sweep(Enemy e, float dt)
        {
            sweep -= dt;
            var dir = Quaternion.Euler(0, 110 * (.5f - sweep / scene.balance.sweepDuration), 0) * sweepOrigin;
            var p = e.t.position;
            e.t.rotation = Quaternion.LookRotation(dir);
            float length = 0;
            while (length < 26 && !arena.room.Solid(p + dir * length, .05f))
                length += .2f;
            scene.fx.Ray(p, p + dir * length, .22f, PulseFX.Coral, .07f);
            if (sweepDodged)
            {
                if (InLane(arena.Pos, p, dir, length, .41f))
                    combat.Hurt(scene.balance.sweepDamage);
            }
            else
            {
                bool eligible = combat.evadeWindow > 0;
                combat.BeamThreat(p, dir, length, .41f, scene.balance.sweepDamage);
                if (eligible && combat.evadeWindow == 0)
                    sweepDodged = true;
            }

            if (sweep <= 0)
                e.wind = scene.balance.sweepRecovery;
        }

        public void Tick(Enemy e, float dt)
        {
            var p = e.t.position;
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
                    e.t.position = p;
                }
            }

            int next = scene.balance.BossStage(life);
            if (stage != next)
            {
                stage = next;
                cycles = 0;
                e.rush = e.wind = 0;
                e.timer = 1.65f;
                arena.ClearRounds();
                scene.fx.Sound(3);
                scene.fx.Ring(Flat(p) + Vector3.up * .09f, 3.4f, PulseFX.Coral);
                if (stage == 2)
                {
                    spawnEnemy(EnemyKind.Scout, new Vector3(-5, .93f, 4), 1);
                    spawnEnemy(EnemyKind.Scout, new Vector3(5, .93f, -4), 2);
                }

                StageChanged?.Invoke(stage);
            }

            e.hit -= dt;
            if (e.rig)
                e.rig.Animate(arena.clock, e.phase, e.timer, e.Flash, e.wind, stage, e.rush > 0, sweep > 0, dt);
            if (sweep > 0)
            {
                Sweep(e, dt);
                return;
            }

            if (e.wind > 0)
            {
                e.wind -= dt;
                e.t.localScale = arena.Chapter.sentinel.transform.localScale * (1 + .037f * Sin(arena.clock * 23));
                return;
            }

            e.t.localScale = arena.Chapter.sentinel.transform.localScale;
            if (e.rush > 0)
            {
                e.rush -= dt;
                e.t.position = arena.room.Slide(p, e.aim * dt * scene.balance.rushSpeed);
                combat.Threat(Flat(e.t.position - arena.Pos).magnitude < 1.8f, Flat(e.t.position - combat.evadeOrigin).magnitude < 1.8f, scene.balance.rushDamage);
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
                e.t.position = arena.room.Slide(p, (e.aim * Clamp(target.magnitude - 6, -1.35f, 1.52f) - .18f * Flat(p)) * dt);
                e.t.rotation = Quaternion.LookRotation(e.aim);
            }

            if (e.timer > 0)
                return;
            cycles++;
            if (e.rig)
                e.rig.Fire(arena.clock);
            e.timer = Max(.1f, scene.balance.attackInterval - stage * scene.balance.stageAcceleration);
            if (stage == 2 && cycles % 2 == 1)
            {
                e.rush = scene.balance.rushDuration;
                scene.fx.Sound(3);
                return;
            }

            if (stage == 3)
            {
                int count = scene.balance.barrageCount;
                for (int i = 0; i < count; i++)
                    projectiles.Pellet(p, Quaternion.Euler(0, 360f * i / count + cycles * 13, 0) * Vector3.forward, 3.7f);
                if (cycles % 2 == 0)
                {
                    sweep = scene.balance.sweepDuration;
                    sweepDodged = false;
                    sweepOrigin = e.aim;
                    scene.fx.Sound(1);
                }

                return;
            }

            if (cycles % 2 == 0)
                projectiles.Laser(e, .36f);
            else
                for (int i = -1; i <= 1; i++)
                    projectiles.Pellet(p, Quaternion.Euler(0, i * 17, 0) * e.aim, 5);
        }
    }
}
