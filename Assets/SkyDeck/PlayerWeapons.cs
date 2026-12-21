using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;
using static SkyDeck.BattleColors;

namespace SkyDeck
{
    internal sealed class PlayerWeapons
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly CombatSkills combat;
        readonly SkillRuntime skills;
        readonly IBattleMode mode;
        readonly DamageResolver damage;
        public PlayerWeapons(DeckBattle scene, BattleArena arena, CombatSkills combat, SkillRuntime skills, IBattleMode mode, DamageResolver damage)
        {
            this.damage = damage;
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            this.skills = skills;
            this.mode = mode;
        }

        public void Fire(float energy)
        {
            bool strong = energy >= scene.balance.piercingThreshold, perfect = energy >= 1 && combat.Perfect;
            int pierced = 0;
            var start = scene.player.Muzzle;
            Vector3 dir = scene.player.transform.forward;
            float distance = mode.ShotDistance(start, dir, strong);
            Enemy nearest = null;
            for (int i = arena.enemies.Count - 1; i >= 0; i--)
            {
                var e = arena.enemies[i];
                Vector3 off = Flat(e.t.position - start);
                float along = Vector3.Dot(off, dir);
                float radius = e.kind == EnemyKind.Sentinel ? 1.68f : (e.Large ? .85f : .67f) + energy * .36f;
                if (along < -1.23f || along > distance || (off - along * dir).sqrMagnitude > radius * radius)
                    continue;
                if (strong)
                {
                    skills.Signal(SkillEvent.ChargedHit, e.t.position, e);
                    if (energy >= 1) skills.Signal(SkillEvent.FullHit, e.t.position, e);
                    if (perfect)
                        skills.Signal(SkillEvent.PerfectHit, e.t.position, e);
                    damage.Hit(e, scene.balance.ShotDamage(energy, perfect, 0), Max(0, along), energy, perfect);
                    if (++pierced == 2)
                        combat.Gain(scene.balance.pierceEnergy);
                }
                else
                {
                    nearest = e;
                    distance = Max(.08f, along);
                }
            }

            if (nearest != null)
            {
                if (energy == 0)
                {
                    combat.Gain(scene.balance.normalEnergy);
                    skills.Signal(SkillEvent.NormalHit, nearest.t.position, nearest);
                }
                else
                    skills.Signal(SkillEvent.ChargedHit, nearest.t.position, nearest);
                damage.Hit(nearest, scene.balance.ShotDamage(energy, false, combat.loadout?.DamageBonus ?? 0), distance, energy);
            }

            Vector3 end = start + dir * distance;
            end.y = Lerp(start.y, .87f, Clamp01(distance / 2));
            if (nearest == null && distance < 26)
                scene.fx.rail.Impact(end, distance, energy * .5f);
            scene.fx.rail.Launch(start, end, energy, scene.view.transform, perfect);
            scene.fx.Sound(perfect ? 6 : strong ? 1 : 0);
            combat.shot = scene.balance.shotInterval + scene.balance.chargeDelay * energy;
            combat.shake = .026f + .124f * energy;
            combat.kick = .58f + .42f * energy;
        }

        public void Sword()
        {
            combat.windup = -1;
            Vector3 start = scene.player.Muzzle, dir = scene.player.transform.forward;
            float distance = mode.ShotDistance(start, dir, combat.CanCharge);
            for (int i = arena.enemies.Count - 1; i >= 0; i--)
            {
                var e = arena.enemies[i];
                float width = combat.SwordRadius + (e.kind == EnemyKind.Sentinel ? 1.38f : e.Large ? .66f : .46f);
                if (!InLane(e.t.position, start, dir, distance, width, 1.23f))
                    continue;
                float along = Max(0, Vector3.Dot(e.t.position - start, dir));
                damage.Hit(e, scene.balance.swordDamage, along, 1, sword: true);
            }

            for (int i = arena.rounds.Count - 1; i >= 0; i--)
            {
                var t = arena.rounds[i].t;
                if (!InLane(t.position, start, dir, distance, combat.SwordRadius, 1.23f))
                    continue;
                scene.fx.Burst(t.position, false, Aqua);
                Object.Destroy(t.gameObject);
                arena.rounds.RemoveAt(i);
            }

            scene.fx.rail.Launch(start, start + dir * distance, 1, scene.view.transform, sword: true);
            scene.fx.Shock(start, scene.view.transform);
            scene.fx.Ring(arena.Pos + Vector3.up * .08f, 4.3f, Aqua, .42f);
            scene.fx.Ring(arena.Pos + Vector3.up * .05f, 3.8f, Snow, .32f);
            scene.fx.Sound(8);
            combat.shake = .18f;
            combat.kick = 1.3f;
            combat.shot = .42f;
        }

        public void Pulse()
        {
            combat.pulse = scene.pulseCooldown;
            skills.Signal(SkillEvent.Pulse, arena.Pos + Vector3.up * .84f);
            mode.Pulse();
            combat.shake = .105f;
            scene.fx.Sound(1);
            scene.fx.Ring(arena.Pos + Vector3.up * .07f, combat.PulseRadius, PulseFX.Cyan);
            scene.fx.Ring(arena.Pos + Vector3.up * .12f, combat.PulseRadius - .15f, Color.white, .4f);
            arena.ClearRounds();
            for (int i = arena.enemies.Count - 1; i >= 0; i--)
                if (Flat(arena.enemies[i].t.position - arena.Pos).magnitude <= combat.PulseRadius)
                {
                    arena.enemies[i].Reveal();
                    damage.Hit(arena.enemies[i], scene.balance.pulseDamage);
                }
        }
    }
}
