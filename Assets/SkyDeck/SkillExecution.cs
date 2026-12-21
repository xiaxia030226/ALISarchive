using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;
using System.Collections.Generic;

namespace SkyDeck
{
    internal sealed class SkillExecution : ISkillHost
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly CombatSkills combat;
        readonly DamageResolver damage;
        public SkillExecution(DeckBattle scene, BattleArena arena, CombatSkills combat, DamageResolver damage)
        {
            this.damage = damage;
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
        }

        readonly List<Enemy> arcTargets = new List<Enemy>(12);
        bool ISkillHost.LowHealth(int percent) => combat.hp * 100 <= combat.MaxHealth * percent;
        int ISkillHost.ApplyEffect(SkillStep s, SkillSignal signal)
        {
            var center = signal.center;
            int result = 0;
            switch (s.op)
            {
                case SkillOp.Split:
                    result = Split(s, center, signal.original);
                    break;
                case SkillOp.Arc:
                    result = Arc(s, center, signal.original);
                    break;
                case SkillOp.Blast:
                    scene.fx.Ring(Flat(center) + Vector3.up * .09f, s.radius, s.color, .36f);
                    scene.fx.Burst(center, false, s.color);
                    for (int n = arena.enemies.Count - 1; n >= 0; n--)
                    {
                        var e = arena.enemies[n];
                        if (!arena.Visible(center, e.t.position, s.radius))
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
                    result = combat.hp;
                    combat.hp = Min(combat.hp + s.amount, combat.MaxHealth);
                    result = combat.hp - result;
                    break;
                case SkillOp.DashRefund:
                    combat.dash = Max(0, combat.dash - s.seconds);
                    break;
                case SkillOp.ClearBullets:
                    for (int n = arena.rounds.Count - 1; n >= 0; n--)
                    {
                        var t = arena.rounds[n].t;
                        if (!arena.Visible(center, t.position, s.radius))
                            continue;
                        scene.fx.Dot(t.position, .22f, PulseFX.Cyan);
                        Object.Destroy(t.gameObject);
                        arena.rounds.RemoveAt(n);
                        result++;
                    }

                    break;
                case SkillOp.Ring:
                    scene.fx.Ring(Flat(center) + Vector3.up * .08f, s.radius, s.color);
                    break;
            }

            return result;
        }

        int Split(SkillStep step, Vector3 from, Enemy original)
        {
            Enemy first = null, second = null;
            float d1 = float.PositiveInfinity, d2 = float.PositiveInfinity;
            foreach (var target in arena.enemies)
            {
                if (target == original || target.cloaked || !arena.Visible(from, target.t.position, step.radius)) continue;
                float d = Flat(target.t.position - from).sqrMagnitude;
                if (d < d1) { second = first; d2 = d1; first = target; d1 = d; }
                else if (d < d2) { second = target; d2 = d; }
            }
            if (first == null) return 0;
            void Fire(Enemy target)
            {
                scene.fx.Shard(from, target.t.position, step.color);
                damage.Hit(target, step.amount, secondary: true, origin: from);
            }
            Fire(first);
            if (second == null) return 1;
            Fire(second);
            return 2;
        }

        int Arc(SkillStep step, Vector3 from, Enemy original)
        {
            arcTargets.Clear();
            for (int j = 0; j < step.jumps; j++)
            {
                Enemy nearest = null;
                float best = float.PositiveInfinity;
                foreach (var e in arena.enemies)
                {
                    if (e.cloaked || e == original || arcTargets.Contains(e))
                        continue;
                    var end = e.t.position;
                    float d = Flat(end - from).sqrMagnitude;
                    if (d >= best || !arena.Visible(from, end, step.radius))
                        continue;
                    best = d;
                    nearest = e;
                }

                if (nearest == null)
                    break;
                arcTargets.Add(nearest);
                var to = nearest.t.position;
                var side = Vector3.Cross(Vector3.up, to - from).normalized;
                var previous = from;
                for (int k = 1; k <= 7; k++)
                {
                    var p = Vector3.Lerp(from, to, k / 7f);
                    if (k < 7)
                        p += side * Random.Range(-.25f, .25f) + Vector3.up * Random.Range(-.18f, .18f);
                    scene.fx.Ray(previous, p, .092f, step.color, .23f);
                    scene.fx.Ray(previous + Vector3.up * .035f, p + Vector3.up * .035f, .035f, Color.white, .16f);
                    previous = p;
                }

                damage.Hit(nearest, step.amount, secondary: true, origin: from);
                from = to;
            }

            return arcTargets.Count;
        }
    }
}
