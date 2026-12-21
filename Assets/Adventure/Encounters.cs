using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    internal sealed class Encounters
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly CombatSkills combat;
        public Encounters(DeckBattle scene, BattleArena arena, CombatSkills combat)
        {
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            projectiles = new EnemyAttacks(scene, arena, combat);
            patrol = new PatrolAI(scene, arena, combat, projectiles, SpawnEnemy);
            boss = new SentinelBoss(scene, arena, combat, projectiles, SpawnEnemy);
        }

        readonly EnemyAttacks projectiles;
        readonly PatrolAI patrol;
        public readonly SentinelBoss boss;
        public void Tick(float dt)
        {
            // Mines may remove themselves and the sentinel may spawn reinforcements.
            if (!arena.Chapter)
            {
                foreach (var e in arena.enemies)
                    Think(e, dt);
            }
            else
                for (int i = arena.enemies.Count - 1; i >= 0; i--)
                {
                    Enemy e = arena.enemies[i];
                    if (e.kind == EnemyKind.Sentinel)
                        boss.Tick(e, dt);
                    else if (e.Specialist)
                    {
                        Hover(e, dt);
                        patrol.Tick(e, dt);
                    }
                    else if (e.kind == EnemyKind.Marksman || e.kind == EnemyKind.Mine)
                        Special(e, dt);
                    else
                        Think(e, dt);
                }

            projectiles.Fly(dt);
            if (combat.hp <= 0)
            {
                arena.finished = true;
                Cursor.visible = true;
            }
        }

        public void UpdateBeam(Station station) => projectiles.UpdateBeam(station);
        public void SpawnEnemy(EnemyKind kind, Vector3 point, int order)
        {
            GameObject template = kind switch
            {
                EnemyKind.Sentinel => arena.Chapter.sentinel,
                EnemyKind.Mine => arena.Chapter.mine,
                EnemyKind.Marksman or EnemyKind.Turret => arena.Chapter.sniper,
                EnemyKind.Guard or EnemyKind.Bulwark or EnemyKind.Mortar or EnemyKind.Elite => scene.guard,
                EnemyKind.Scout or EnemyKind.Medic or EnemyKind.Phantom or EnemyKind.Carrier => scene.scout,
                _ => throw new System.ArgumentOutOfRangeException(nameof(kind))
            };
            int life = scene.balance.EnemyHealth((int)kind);
            var enemy = new Enemy(template, kind, point, arena.Pos, life, 1.65f + .41f * (order % 3), order);
            if (enemy.Specialist) RobotTrim.Equip(enemy, scene.fx);
            if (kind == EnemyKind.Elite) enemy.shield = scene.balance.eliteShield;
            arena.enemies.Add(enemy);
            scene.fx.Ring(Flat(point) + Vector3.up * .05f, 1.35f, PulseFX.Coral, .56f);
        }

        public void Hover(Enemy e, float dt)
        {
            var p = e.t.position;
            p.y = e.kind == EnemyKind.Mine ? .49f + .042f * Sin(arena.clock * 18 + e.phase) : .88f + .105f * Sin(arena.clock * 3 + e.phase);
            if (e.kind == EnemyKind.Turret || e.kind == EnemyKind.Mortar) p.y = .88f;
            if (e.kind == EnemyKind.Carrier) p.y += .4f;
            e.t.position = p;
            if (e.rig)
                e.rig.Animate(arena.clock, e.phase, e.timer, e.Flash, e.wind, dt: dt);
            if (e.flight)
                e.flight.Animate(arena.clock, e.phase, e.timer, e.Flash);
        }

        void Think(Enemy e, float dt)
        {
            var step = e.Steer(arena.Pos, arena.enemies, arena.elapsed, dt);
            if (e.timer > Enemy.LockTime)
                e.t.position = arena.Chapter ? arena.room.Slide(e.t.position, step) : Constrain(e.t.position + step);
            Hover(e, dt);
            if (e.aim.sqrMagnitude > .5f)
                e.t.rotation = Quaternion.LookRotation(e.aim) * Quaternion.Euler(-10, 0, e.Flash > 0 ? 16 : 5 * Sin(arena.clock * 3 + e.phase));
            if (e.timer > 0)
                return;
            for (int i = e.Heavy ? -1 : 0; i <= (e.Heavy ? 1 : 0); i++)
            {
                projectiles.Pellet(e.t.position, Quaternion.Euler(0, 14 * i, 0) * e.aim, 3.5f + arena.wave * .45f);
            }

            if (e.flight)
                e.flight.Shoot(arena.clock);
            if (e.rig)
                e.rig.Fire(arena.clock);
            scene.fx.Dot(e.flight ? e.flight.muzzle.position : e.t.position + e.aim * .51f, .33f, PulseFX.Coral);
            e.timer = Max(.1f, (e.Heavy ? scene.balance.guardInterval : scene.balance.scoutInterval) - arena.wave * scene.balance.waveAcceleration);
        }

        void Special(Enemy e, float dt)
        {
            var p = e.t.position;
            var delta = Flat(arena.Pos - p);
            var d = delta.normalized;
            e.hit -= dt;
            Hover(e, dt);
            if (e.kind == EnemyKind.Mine)
            {
                if (e.wind <= 0 && delta.magnitude > 1.6f)
                {
                    e.t.position = arena.room.Slide(e.t.position, d * 3.5f * dt);
                    e.t.rotation = Quaternion.LookRotation(d);
                    e.timer = 1;
                }
                else
                {
                    if (e.wind == 0)
                    {
                        e.wind = .78f;
                        scene.fx.Ring(Flat(p) + Vector3.up * .08f, 2.28f, PulseFX.Coral, .78f);
                    }

                    e.wind -= dt;
                    e.timer = e.wind;
                    if (e.wind <= 0)
                    {
                        combat.Threat(delta.magnitude < 2.28f, Flat(combat.evadeOrigin - p).magnitude < 2.28f, scene.balance.mineDamage);
                        scene.fx.Burst(p, true, PulseFX.Coral);
                        arena.enemies.Remove(e);
                        Object.Destroy(e.t.gameObject);
                    }
                }

                return;
            }

            e.timer -= dt;
            if (e.timer > .8f)
            {
                e.aim = d;
                e.t.position = arena.room.Slide(e.t.position, (d * Clamp(delta.magnitude - 7, -1, 1) + Vector3.Cross(d, Vector3.up) * Sin(arena.clock + e.phase)) * dt);
            }

            if (e.aim.sqrMagnitude > .1f)
                e.t.rotation = Quaternion.LookRotation(e.aim);
            if (e.timer <= 0)
            {
                if (e.rig)
                    e.rig.Fire(arena.clock);
                projectiles.Laser(e, .26f);
                e.timer = scene.balance.marksmanInterval;
            }
        }
    }
}
