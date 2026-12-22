using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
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
            float phase = Repeat(arena.clock + s.id * 1.5f, 3.1f);
            bool active = phase < 1.36f;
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
                    bool immuneBeforeHit = combat.Health.immune > 0;
                    bool contact = Flat(arena.Pos - p).sqrMagnitude <= .29f;
                    combat.Threat(contact, Flat(combat.evadeOrigin - p).sqrMagnitude <= .29f, scene.balance.bulletDamage);
                    if (!contact || immuneBeforeHit)
                        continue;
                }

                arena.RemoveRound(i);
            }
        }
    }
}
