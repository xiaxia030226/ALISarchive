using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    // 汇集伤害修正、减伤、核心判定、击杀和移除。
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
            // 先计算装备加成，再按实际攻击来源判断盾卫正面和护盾吸收。
            damage = e.Mitigate(damage, origin ?? arena.Pos);
            bool core = e.kind == EnemyKind.Sentinel && e.wind > 0;
            if (core)
            {
                damage = RoundToInt(damage * balance.coreMultiplier);
                if (!sword && !secondary)
                    combat.Gain(balance.coreEnergy);
            }

            e.loss += damage;
            e.hp -= damage;
            e.hit = .115f + RailFX.Flight(distance);
            combat.hitMark = .12f;
            // 同步通知表现层，此时仍能找到目标外壳，随后才从战场移除。
            combat.Events.Hit(new DamageResult(e, damage, distance, energy, core, perfect, sword));
            if (e.hp > 0)
                return;
            arena.State.kills++;
            // 附加击杀仍计战果，但不能再触发直接击破类技能。
            if (!sword && !secondary)
                skills.Signal(SkillEvent.Kill, e.Position, e);
            if (!sword && !secondary) arena.Cores?.TriggerAt(Trigger.Kill, e.Position, e);
            combat.Knockout(e.kind, sword || secondary);
            arena.Retire(e, distance >= 0);
        }
    }
}
