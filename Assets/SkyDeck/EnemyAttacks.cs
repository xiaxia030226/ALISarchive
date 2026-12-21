using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    internal sealed class EnemyAttacks
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly CombatSkills combat;
        public EnemyAttacks(DeckBattle scene, BattleArena arena, CombatSkills combat)
        {
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
        }

        public void UpdateBeam(Station s)
        {
            var p = s.Point;
            float phase = Repeat(arena.clock + s.id * 1.5f, 3.1f);
            bool active = phase < 1.36f;
            s.model.localScale = new Vector3(1, active ? 1 : .04f, 1);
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
            var t = Object.Instantiate(scene.bolt, p, Quaternion.identity).transform;
            t.gameObject.SetActive(true);
            arena.rounds.Add(new BattleArena.Round { t = t, velocity = direction * speed });
        }

        public void Laser(Enemy e, float width)
        {
            var start = e.t.position;
            float len = 0;
            while (len < 30 && !arena.room.Solid(start + len * e.aim, .01f))
                len += .1f;
            scene.fx.Ray(start, start + len * e.aim, width * 1.6f, PulseFX.Coral, .32f);
            scene.fx.Sound(1);
            combat.BeamThreat(start, e.aim, len, width + .29f, scene.balance.laserDamage);
        }

        public void Fly(float dt)
        {
            for (int i = arena.rounds.Count - 1; i >= 0; i--)
            {
                var r = arena.rounds[i];
                var p = r.t.position + r.velocity * dt;
                r.t.position = p;
                if (arena.Chapter ? !arena.room.Solid(p, .07f) : Abs(p.x) < 16 && Abs(p.z) < 6.6f)
                {
                    bool immuneBeforeHit = combat.immune > 0;
                    bool contact = Flat(arena.Pos - p).sqrMagnitude <= .29f;
                    combat.Threat(contact, Flat(combat.evadeOrigin - p).sqrMagnitude <= .29f, scene.balance.bulletDamage);
                    if (!contact || immuneBeforeHit)
                        continue;
                }

                Object.Destroy(r.t.gameObject);
                arena.rounds.RemoveAt(i);
            }
        }
    }
}
