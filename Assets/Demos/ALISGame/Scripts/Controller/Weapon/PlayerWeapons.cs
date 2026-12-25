using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;
using static SkyDeck.BattleColors;

namespace SkyDeck
{
    // 分别处理直线射击、宽通道必杀和圆形脉冲。
    internal sealed partial class PlayerWeapons
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        readonly SkillRuntime skills;
        readonly IBattleMode mode;
        readonly DamageResolver damage;
        public PlayerWeapons(DeckBattle scene, BattleArena arena, PlayerModel combat, SkillRuntime skills, IBattleMode mode, DamageResolver damage)
        {
            this.damage = damage;
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            this.skills = skills;
            this.mode = mode;
            combat.Events.Reset += ClearRail;
        }

        public void Fire(float energy)
        {
            bool strong = energy >= scene.balance.piercingThreshold, perfect = energy >= 1 && combat.Perfect;
            int pierced = 0;
            var start = scene.player.Muzzle;
            Vector3 dir = scene.player.transform.forward;
            // 先结算墙和射击机关，再在剩余射程里选择敌人。
            float distance = mode.ShotDistance(start, dir, strong);
            if (arena.Chapter && energy == 0)
            {
                Launch(start,dir,distance,false);
                arena.Cores?.Rules.Shots(Faction.Player,start,dir,0,SideShot);
                scene.fx.Sound(0);
                combat.Weapon.shot=scene.balance.shotInterval;
                combat.shake=.026f;
                combat.kick=.58f;
                return;
            }
            Enemy nearest = null, first = null;
            float closest = float.MaxValue;
            for (int i = arena.enemies.Count - 1; i >= 0; i--)
            {
                var e = arena.enemies[i];
                Vector3 off = Flat(e.Position - start);
                float along = Vector3.Dot(off, dir);
                float radius = e.kind == EnemyKind.Sentinel ? 1.68f : (e.Large ? .85f : .67f) + energy * .36f;
                if (along < -1.23f || along > distance || (off - along * dir).sqrMagnitude > radius * radius)
                    continue;
                // 贯穿逐个结算并允许移除目标，非贯穿则不断缩短距离，只留下最近者。
                if (along < closest) { closest = along; first = e; }
                if (strong)
                {
                    skills.Signal(SkillEvent.ChargedHit, e.Position, e);
                    if (energy >= 1) skills.Signal(SkillEvent.FullHit, e.Position, e);
                    if (perfect)
                        skills.Signal(SkillEvent.PerfectHit, e.Position, e);
                    damage.Hit(e, scene.balance.ShotDamage(energy, perfect, 0), Max(0, along), energy, perfect);
                    // 每发只在穿到第二个目标时奖励一次，不按后续目标数累加。
                    if (++pierced == 2)
                        combat.Gain(scene.balance.pierceEnergy);
                }
                else
                {
                    nearest = e;
                    distance = Max(.08f, along);
                }
            }

            if (first != null) arena.Cores?.TriggerAt(energy > 0 ? Trigger.Charge : Trigger.Shot, first.Position, first);
            if (nearest != null)
            {
                if (energy == 0)
                {
                    combat.Gain(scene.balance.normalEnergy);
                    skills.Signal(SkillEvent.NormalHit, nearest.Position, nearest);
                }
                else
                    skills.Signal(SkillEvent.ChargedHit, nearest.Position, nearest);
                damage.Hit(nearest, scene.balance.ShotDamage(energy, false, combat.loadout?.DamageBonus ?? 0), distance, energy);
            }

            (mode as ChapterFlow)?.CheckRelays(start,dir,distance);
            Vector3 end = start + dir * distance;
            end.y = Lerp(start.y, .87f, Clamp01(distance / 2));
            if (nearest == null && distance < 26)
                scene.fx.rail.Impact(end, distance, energy * .5f);
            scene.fx.rail.Launch(start, end, energy, scene.view.transform, perfect);
            if (energy == 0) arena.Cores?.Rules.Shots(Faction.Player, start, dir, 0, SideShot);
            scene.fx.Sound(perfect ? 6 : strong ? 1 : 0);
            combat.Weapon.shot = scene.balance.shotInterval + scene.balance.chargeDelay * energy;
            combat.shake = .026f + .124f * energy;
            combat.kick = .58f + .42f * energy;
        }

        // 副弹只结算伤害，不再派发命中和击破事件。
        void SideShot(Vector3 start, Vector3 dir, float speed)
        {
            float length = mode.ShotDistance(start, dir, false);
            if(arena.Chapter){ Launch(start,dir,length,true); return; }
            Enemy target = null;
            foreach (var e in arena.enemies)
            {
                var offset = Flat(e.Position - start);
                float t = Vector3.Dot(offset, dir);
                float width = e.kind == EnemyKind.Sentinel ? 1.68f : e.Large ? .85f : .67f;
                if (t < -1.23f || t > length || (offset - t * dir).magnitude > width) continue;
                length = Max(.08f, t);
                target = e;
            }
            if (target != null) damage.Hit(target, scene.balance.ShotDamage(0, false, 0), length, secondary: true);
            scene.fx.rail.Launch(start, start + dir * length, 0, scene.view.transform, false);
        }

        public void Sword()
        {
            combat.Weapon.windup = -1;
            Vector3 start = scene.player.Muzzle, dir = scene.player.transform.forward;
            float distance = mode.ShotDistance(start, dir, combat.CanCharge);
            for (int i = arena.enemies.Count - 1; i >= 0; i--)
            {
                var e = arena.enemies[i];
                float width = combat.SwordRadius + (e.kind == EnemyKind.Sentinel ? 1.38f : e.Large ? .66f : .46f);
                if (!InLane(e.Position, start, dir, distance, width, 1.23f))
                    continue;
                float along = Max(0, Vector3.Dot(e.Position - start, dir));
                damage.Hit(e, scene.balance.swordDamage, arena.Chapter ? 0 : along, 1, sword: true);
            }

            for (int i = arena.rounds.Count - 1; i >= 0; i--)
            {
                var t = arena.rounds[i];
                if (!InLane(t.Position, start, dir, distance, combat.SwordRadius, 1.23f))
                    continue;
                scene.fx.Burst(t.Position, false, Aqua);
                arena.RemoveRound(i);
            }

            if (arena.Chapter) Beam(start,dir,distance);
            else scene.fx.rail.Launch(start, start + dir * distance, 1, scene.view.transform, sword: true);
            scene.fx.Shock(start, scene.view.transform);
            scene.fx.Ring(arena.Pos + Vector3.up * .08f, 4.3f, Aqua, .42f);
            scene.fx.Ring(arena.Pos + Vector3.up * .05f, 3.8f, Snow, .32f);
            scene.fx.Sound(8);
            combat.shake = .18f;
            combat.kick = 1.3f;
            combat.Weapon.shot = .42f;
        }

        public void Pulse()
        {
            combat.pulse = scene.pulseCooldown;
            skills.Signal(SkillEvent.Pulse, arena.Pos + Vector3.up * .84f);
            mode.Pulse();
            arena.Cores?.TriggerAt(Trigger.Pulse, arena.Pos);
            combat.shake = .105f;
            scene.fx.Sound(1);
            scene.fx.Ring(arena.Pos + Vector3.up * .07f, combat.PulseRadius, PulseFX.Cyan);
            scene.fx.Ring(arena.Pos + Vector3.up * .12f, combat.PulseRadius - .15f, Color.white, .4f);
            // 脉冲清除当前全场弹幕，只有下方的敌人伤害受半径限制。
            arena.ClearRounds();
            for (int i = arena.enemies.Count - 1; i >= 0; i--)
                if (Flat(arena.enemies[i].Position - arena.Pos).magnitude <= combat.PulseRadius)
                {
                    arena.enemies[i].Reveal();
                    damage.Hit(arena.enemies[i], scene.balance.pulseDamage);
                }
        }
    }
}
