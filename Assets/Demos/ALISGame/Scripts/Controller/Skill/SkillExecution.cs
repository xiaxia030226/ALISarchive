using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;
using System.Collections.Generic;

namespace SkyDeck
{
    // 执行图中的实际效果，做目标筛选、连锁、区域伤害和资源修改。
    internal sealed class SkillExecution : ISkillHost
    {
        readonly PulseFX fx;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        readonly DamageResolver damage;
        public readonly SkillFields Fields;
        public SkillExecution(PulseFX fx, BattleArena arena, PlayerModel combat, DamageResolver damage)
        {
            this.damage = damage;
            Fields = new SkillFields(fx, arena, combat, damage);
            this.fx = fx;
            this.arena = arena;
            this.combat = combat;
        }

        readonly List<Enemy> arcTargets = new List<Enemy>(12);
        bool ISkillHost.LowHealth(int percent) => combat.Health.hp * 100 <= combat.MaxHealth * percent;
        int ISkillHost.ApplyEffect(SkillStep s, SkillSignal signal)
        {
            var center = signal.center;
            int result = 0;
            switch (s.op)
            {
                case SkillOp.DelayedBlast:
                case SkillOp.RepairZone:
                case SkillOp.Intercept:
                    return Fields.Apply(s, center);
                case SkillOp.Split:
                    result = Split(s, center, signal.original);
                    break;
                case SkillOp.Arc:
                    result = Arc(s, center, signal.original);
                    break;
                case SkillOp.Blast:
                    fx.Ring(Flat(center) + Vector3.up * .09f, s.radius, s.color, .36f);
                    fx.Burst(center, false, s.color);
                    for (int n = arena.enemies.Count - 1; n >= 0; n--)
                    {
                        var e = arena.enemies[n];
                        if (!arena.Visible(center, e.Position, s.radius))
                            continue;
                        damage.Hit(e, s.amount, secondary: true, origin: center);
                        result++;
                    }

                    break;
                case SkillOp.Energy:
                    result = combat.power;
                    combat.Gain(s.amount);
                    result = combat.power - result;
                    break;
                case SkillOp.Heal:
                    result = combat.Health.hp;
                    combat.Health.hp = Min(combat.Health.hp + s.amount, combat.MaxHealth);
                    result = combat.Health.hp - result;
                    break;
                case SkillOp.DashRefund:
                    combat.dash = Max(0, combat.dash - s.seconds);
                    break;
                case SkillOp.ClearBullets:
                    for (int n = arena.rounds.Count - 1; n >= 0; n--)
                    {
                        var t = arena.rounds[n];
                        if (!arena.Visible(center, t.Position, s.radius))
                            continue;
                        fx.Dot(t.Position, .22f, PulseFX.Cyan);
                        arena.RemoveRound(n);
                        result++;
                    }

                    break;
                case SkillOp.Ring:
                    fx.Ring(Flat(center) + Vector3.up * .08f, s.radius, s.color);
                    break;
            }

            return result;
        }

        int Split(SkillStep step, Vector3 from, Enemy original)
        {
            // 分裂弹共用一个起点，只保留距离最近的两名合格目标。
            Enemy first = null, second = null;
            float d1 = float.PositiveInfinity, d2 = float.PositiveInfinity;
            foreach (var target in arena.enemies)
            {
                if (target == original || target.cloaked || !arena.Visible(from, target.Position, step.radius)) continue;
                float d = Flat(target.Position - from).sqrMagnitude;
                if (d < d1) { second = first; d2 = d1; first = target; d1 = d; }
                else if (d < d2) { second = target; d2 = d; }
            }
            if (first == null) return 0;
            void Fire(Enemy target)
            {
                fx.Shard(from, target.Position, step.color);
                damage.Hit(target, step.amount, secondary: true, origin: from);
            }
            Fire(first);
            if (second == null) return 1;
            Fire(second);
            return 2;
        }

        int Arc(SkillStep step, Vector3 from, Enemy original)
        {
            // 每次电弧独立去重，下一跳从刚命中的位置重新寻找可见目标。
            arcTargets.Clear();
            for (int j = 0; j < step.jumps; j++)
            {
                Enemy nearest = null;
                float best = float.PositiveInfinity;
                foreach (var e in arena.enemies)
                {
                    if (e.cloaked || e == original || arcTargets.Contains(e))
                        continue;
                    var end = e.Position;
                    float d = Flat(end - from).sqrMagnitude;
                    if (d >= best || !arena.Visible(from, end, step.radius))
                        continue;
                    best = d;
                    nearest = e;
                }

                if (nearest == null)
                    break;
                arcTargets.Add(nearest);
                var to = nearest.Position;
                var side = Vector3.Cross(Vector3.up, to - from).normalized;
                var previous = from;
                for (int k = 1; k <= 7; k++)
                {
                    var p = Vector3.Lerp(from, to, k / 7f);
                    if (k < 7)
                        p += side * Random.Range(-.25f, .25f) + Vector3.up * Random.Range(-.18f, .18f);
                    fx.Ray(previous, p, .092f, step.color, .23f);
                    fx.Ray(previous + Vector3.up * .035f, p + Vector3.up * .035f, .035f, Color.white, .16f);
                    previous = p;
                }

                damage.Hit(nearest, step.amount, secondary: true, origin: from);
                from = to;
            }

            return arcTargets.Count;
        }
    }
}
