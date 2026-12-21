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
                case SkillOp.Arc:
                    result = Arc(s, center, signal.original);
                    break;
                case SkillOp.Blast:
                    scene.fx.Ring(Flat(center) + Vector3.up * .09f, s.radius, s.color, .36f);
                    scene.fx.Burst(center, false, s.color);
                    for (int n = arena.enemies.Count - 1; n >= 0; n--)
                    {
                        var e = arena.enemies[n];
                        if (!WithinReach(center, e.t.position, s.radius))
                            continue;
                        damage.Hit(e, s.amount);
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
                        if (!WithinReach(center, t.position, s.radius))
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

        bool WithinReach(Vector3 from, Vector3 to, float radius)
        {
            var line = Flat(to - from);
            if (line.sqrMagnitude > radius * radius)
                return false;
            if (!arena.Chapter)
                return true;
            float length = line.magnitude;
            if (length < .001f)
                return true;
            var dir = line / length;
            for (float t = .1f; t < length; t += .1f)
                if (arena.room.Solid(from + t * dir, 0))
                    return false;
            return true;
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
                    if (e == original || arcTargets.Contains(e))
                        continue;
                    var end = e.t.position;
                    float d = Flat(end - from).sqrMagnitude;
                    if (d >= best || !WithinReach(from, end, step.radius))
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

                damage.Hit(nearest, step.amount);
                from = to;
            }

            return arcTargets.Count;
        }
    }
}
