using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    // 计算敌弹下一步、激光遮挡和地面激光周期，提交威胁。
    internal sealed class EnemyAttacks
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        public EnemyAttacks(DeckBattle scene, BattleArena arena, PlayerModel combat)
        {
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
        }

        public void UpdateBeam(DeviceModel s)
        {
            var p = s.Point;
            // 共用战斗时钟，用编号错开激光周期，因此暂停和慢动作会同步影响所有光带。
            float phase = Repeat(arena.clock + s.id * 1.5f, 3.1f);
            // The shot-counting tutorial needs a safe place to watch both demonstrations.
            bool active = phase < 1.36f && !arena.Cores.InShotLesson;
            s.SetBeam(active);
            if (active && Abs(arena.Pos.x - p.x) < .32f && Abs(arena.Pos.z) < 3.2f)
            {
                // Only a newly energised strip can award a dodge.
                if (phase < .12f)
                    combat.Threat(true, false, scene.balance.barrierDamage);
                else
                    combat.Hurt(scene.balance.barrierDamage);
            }
        }

        public void Pellet(Vector3 p, Vector3 direction, float speed)
        {
            arena.Shoot(p, direction * speed);
            arena.Cores?.Rules.Shots(Faction.Enemy, p, direction, speed, SideShot);
        }

        void SideShot(Vector3 p, Vector3 side, float speed)
        {
            arena.Shoot(p, side * speed);
            scene.fx.Ray(p, p + side, .08f, Color.yellow, .15f);
        }

        public void Laser(Enemy e, float width)
        {
            var start = e.Position;
            float len = 0;
            while (len < 30 && !arena.room.Solid(start + len * e.aim, .01f))
                len += .1f;
            scene.fx.Ray(start, start + len * e.aim, width * 1.6f, PulseFX.Coral, .32f);
            scene.fx.Sound(1);
            combat.BeamThreat(arena.Pos, start, e.aim, len, width + .29f, scene.balance.laserDamage);
        }

        public void Fly(float dt)
        {
            for (int i = arena.rounds.Count - 1; i >= 0; i--)
            {
                var r = arena.rounds[i];
                var p = r.Advance(dt);
                arena.Sync(r);
                if (arena.Chapter ? !arena.room.Solid(p, .07f) : Abs(p.x) < 16 && Abs(p.z) < 6.6f)
                {
                    // 必须取命中前的值，因为这次受伤本身也可能启动无敌。
                    bool immuneBeforeHit = combat.Health.immune > 0;
                    bool contact = Flat(arena.Pos - p).sqrMagnitude <= .29f;
                    combat.Threat(contact, Flat(combat.evadeOrigin - p).sqrMagnitude <= .29f, scene.balance.bulletDamage);
                    // 接触前已无敌时，子弹仍会继续飞行，之后可能再次碰到玩家。
                    if (!contact || immuneBeforeHit)
                        continue;
                }

                arena.RemoveRound(i);
            }
        }
    }
}
