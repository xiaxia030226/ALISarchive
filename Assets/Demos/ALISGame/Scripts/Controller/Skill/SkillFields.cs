using UnityEngine;
using System.Collections.Generic;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    // Both the training preview and chapter run these effects on the combat clock.
    internal sealed class SkillFields
    {
        public sealed class Field
        {
            public Vector3 point;
            public float remaining, radius;
            public int damage;
            public Color color;
            public bool hostile, echo, heal;
        }

        readonly BattleArena arena;
        readonly PlayerModel player;
        readonly DamageResolver damage;
        readonly PulseFX fx;
        public readonly List<Field> fields = new List<Field>();
        public SkillFields(PulseFX fx, BattleArena arena, PlayerModel player, DamageResolver damage)
        {
            this.fx = fx;
            this.arena = arena;
            this.damage = damage;
            this.player = player;
            player.Events.Reset += fields.Clear;
        }

        public int Apply(SkillStep step, Vector3 point)
        {
            var p = Flat(point);
            if (step.op == SkillOp.RepairZone)
            {
                var field = new Field { point=p, radius=step.radius, remaining=step.seconds, heal=true, damage=step.amount, color=step.color };
                fields.Add(field);
                fx.prism.Repair(field);
            }
            else if (step.op == SkillOp.DelayedBlast)
            {
                Schedule(p, step.radius, step.amount, step.seconds, false, false, step.color);
                var cores = arena.Cores;
                if (cores != null)
                {
                    int mask = cores.Rules.Capture(RuleEffect.EchoBlast, Faction.Player);
                    cores.Rules.ScheduleEcho(this, mask, p, step.radius, step.amount, step.seconds, false, step.color);
                }
            }
            else
            {
                int before = arena.rounds.Count;
                for (int i = before - 1; i >= 0; i--)
                    if (Flat(arena.rounds[i].Position - p).sqrMagnitude <= step.radius * step.radius)
                        arena.RemoveRound(i);
                fx.prism.Emit(PrismFX.Glyph.Shield,p+Vector3.up*.08f,step.radius,new Color32(62,149,255,255),.38f);
                return before - arena.rounds.Count;
            }
            return 1;
        }

        public void Schedule(Vector3 p, float radius, int amount, float delay, bool hostile, bool echo, Color color)
        {
            fields.Add(new Field { point = p, radius = radius, damage = amount, remaining = delay, hostile = hostile, echo = echo, color = color });
            if(hostile) fx.Warning(p+Vector3.up*.07f,radius,delay);
            else fx.prism.Emit(PrismFX.Glyph.Sigil,p+Vector3.up*.07f,radius,echo ? Color.yellow : color,delay);
        }

        void Resolve(Field f)
        {
            fx.Burst(f.point + Vector3.up * .4f, true, f.color);
            if (f.hostile)
            {
                player.Threat(Flat(arena.Pos - f.point).magnitude < f.radius,
                    Flat(player.evadeOrigin - f.point).magnitude < f.radius, f.damage);
                return;
            }
            for (int i = arena.enemies.Count - 1; i >= 0; i--)
            {
                var e = arena.enemies[i];
                if (Flat(e.Position - f.point).magnitude < f.radius)
                    damage.Hit(e, f.damage, secondary: true, origin: f.point);
            }
        }

        public void Tick(float dt)
        {
            for (int i = fields.Count - 1; i >= 0; i--)
            {
                var f = fields[i];
                f.remaining -= dt;
                if (f.heal && player.Health.hp > 0 && player.Health.hp < player.MaxHealth &&
                    Flat(arena.Pos - f.point).magnitude <= f.radius)
                {
                    player.Health.hp = Mathf.Min(player.MaxHealth, player.Health.hp + f.damage);
                    f.remaining = 0;
                    fx.Burst(f.point, false, f.color);
                }
                if (f.remaining > 0) continue;
                fields.RemoveAt(i);
                if (!f.heal) Resolve(f);
            }

        }
    }
}
