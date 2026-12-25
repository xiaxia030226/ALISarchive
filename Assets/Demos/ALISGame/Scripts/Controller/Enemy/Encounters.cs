using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    // 分派普通机、狙击、自爆、专职机和首领，随后更新弹幕和死亡。
    internal sealed class Encounters
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        public Encounters(DeckBattle scene, BattleArena arena, PlayerModel combat)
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
                    if (e.site >= 0 && e.site != 6)
                    {
                        float distance=Flat(e.Position-arena.Pos).magnitude;
                        if(distance>27)continue;
                        if(!e.alert && (arena.Visible(e.Position,arena.Pos,11) ||
                            (combat.Weapon.shot>0 && distance<15))) e.alert=true;
                        if(Flat(e.home-arena.Pos).magnitude>16)e.alert=false;
                        if(!e.alert)
                        {
                            Hover(e,dt);
                            var destination=e.home;
                            if(e.site==1 && distance>6)destination.z+=Sin(arena.clock+e.phase)*2;
                            e.Position=arena.room.Slide(e.Position,Flat(Vector3.MoveTowards(e.Position,destination,dt*3)-e.Position));
                            continue;
                        }
                    }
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

            // 所有敌人行动结束后再推进弹幕，包括这一帧刚发射的子弹。
            arena.Cores?.Flush();
            projectiles.Fly(dt);
            arena.Cores?.Flush();
            if (combat.Health.hp <= 0)
            {
                arena.State.finished = true;
                Cursor.visible = true;
            }
        }

        public void UpdateBeam(DeviceModel station) => projectiles.UpdateBeam(station);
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
            var enemy = new Enemy(kind, point, arena.Pos, life, 1.65f + .41f * (order % 3), order);
            if (kind == EnemyKind.Elite) enemy.shield = scene.balance.eliteShield;
            arena.Spawn(template, enemy);
            scene.fx.Ring(Flat(point) + Vector3.up * .05f, 1.35f, PulseFX.Coral, .56f);
        }

        public void Hover(Enemy e, float dt)
        {
            var p = e.Position;
            p.y = e.kind == EnemyKind.Mine ? .49f + .042f * Sin(arena.clock * 18 + e.phase) : .88f + .105f * Sin(arena.clock * 3 + e.phase);
            if (e.kind == EnemyKind.Turret || e.kind == EnemyKind.Mortar) p.y = .88f;
            if (e.kind == EnemyKind.Carrier) p.y += .4f;
            e.Position = p;
            arena.View(e).Animate(e, arena.clock, dt);
        }

        void Think(Enemy e, float dt)
        {
            var step = e.Steer(arena.Pos, arena.enemies, arena.elapsed, dt);
            if (e.timer > Enemy.LockTime)
                e.Position = arena.Chapter ? arena.room.Slide(e.Position, step) : Constrain(e.Position + step);
            Hover(e, dt);
            if (e.aim.sqrMagnitude > .5f)
                e.Rotation = Quaternion.LookRotation(e.aim) * Quaternion.Euler(-10, 0, e.Flash > 0 ? 16 : 5 * Sin(arena.clock * 3 + e.phase));
            if (e.timer > 0)
                return;
            for (int i = e.Heavy ? -1 : 0; i <= (e.Heavy ? 1 : 0); i++)
            {
                projectiles.Pellet(e.Position, Quaternion.Euler(0, 14 * i, 0) * e.aim, 3.5f + arena.State.wave * .45f);
            }

            arena.View(e).Fire(arena.clock);
            scene.fx.Dot(arena.View(e).flight ? arena.View(e).flight.muzzle.position : e.Position + e.aim * .51f, .33f, PulseFX.Coral);
            e.timer = Max(.1f, (e.Heavy ? scene.balance.guardInterval : scene.balance.scoutInterval) - arena.State.wave * scene.balance.waveAcceleration);
        }

        void Special(Enemy e, float dt)
        {
            var p = e.Position;
            var delta = Flat(arena.Pos - p);
            var d = delta.normalized;
            e.hit -= dt;
            Hover(e, dt);
            if (e.kind == EnemyKind.Mine)
            {
                if (e.wind <= 0 && delta.magnitude > 1.6f)
                {
                    e.Position = arena.room.Slide(e.Position, d * 3.5f * dt);
                    e.Rotation = Quaternion.LookRotation(d);
                    e.timer = 1;
                }
                else
                {
                    if (e.wind == 0)
                    {
                        arena.Cores?.WarnEnemy(e, p, 2.28f, .78f);
                        e.wind = .78f;
                        scene.fx.prism.Warning(e, p, 2.28f, .78f);
                    }

                    e.wind -= dt;
                    e.timer = e.wind;
                    if (e.wind <= 0)
                    {
                        combat.Threat(delta.magnitude < 2.28f, Flat(combat.evadeOrigin - p).magnitude < 2.28f, scene.balance.mineDamage);
                        scene.fx.Burst(p, true, PulseFX.Coral);
                        arena.Cores?.EchoEnemy(e, p, 2.28f, scene.balance.mineDamage);
                        arena.Retire(e);
                    }
                }

                return;
            }

            e.timer -= dt;
            if (e.timer > .8f)
            {
                e.aim = d;
                e.Position = arena.room.Slide(e.Position, (d * Clamp(delta.magnitude - 7, -1, 1) + Vector3.Cross(d, Vector3.up) * Sin(arena.clock + e.phase)) * dt);
            }

            if (e.aim.sqrMagnitude > .1f)
                e.Rotation = Quaternion.LookRotation(e.aim);
            if (e.timer <= 0)
            {
                if (arena.View(e).rig)
                    arena.View(e).rig.Fire(arena.clock);
                projectiles.Laser(e, .26f);
                e.timer = scene.balance.marksmanInterval;
            }
        }
    }
}
