using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    internal sealed class DamageResolver
    {
        readonly CombatBalance balance;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        readonly SkillRuntime skills;
        public DamageResolver(CombatBalance balance, BattleArena arena, PlayerModel combat, SkillRuntime skills)
        {
            this.balance = balance;
            this.arena = arena;
            this.combat = combat;
            this.skills = skills;
        }

        public void Hit(Enemy e, int damage, float distance = -1, float energy = 0, bool perfect = false, bool sword = false, bool secondary = false, Vector3? origin = null)
        {
            if (combat.loadout != null) damage = combat.loadout.ScaleDamage(damage, combat.Health.hp);
            damage = e.Mitigate(damage, origin ?? arena.Pos);
            bool core = e.kind == EnemyKind.Sentinel && e.wind > 0;
            if (core)
            {
                damage = RoundToInt(damage * balance.coreMultiplier);
                if (!sword)
                    combat.Gain(balance.coreEnergy);
            }

            e.loss += damage;
            e.hp -= damage;
            e.hit = .115f + RailFX.Flight(distance);
            combat.hitMark = .12f;
            combat.Events.Hit(new DamageResult(e, damage, distance, energy, core, perfect, sword));
            if (e.hp > 0)
                return;
            arena.State.kills++;
            if (!sword && !secondary)
                skills.Signal(SkillEvent.Kill, e.Position, e);
            combat.Knockout(e.kind, sword);
            arena.Retire(e, distance >= 0);
        }
    }
}
