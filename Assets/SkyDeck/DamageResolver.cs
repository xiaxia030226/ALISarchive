using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    internal sealed class DamageResolver
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly CombatSkills combat;
        readonly SkillRuntime skills;
        public DamageResolver(DeckBattle scene, BattleArena arena, CombatSkills combat, SkillRuntime skills)
        {
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            this.skills = skills;
        }

        public void Hit(Enemy e, int damage, float distance = -1, float energy = 0, bool perfect = false, bool sword = false, bool secondary = false, Vector3? origin = null)
        {
            if (combat.loadout != null) damage = combat.loadout.ScaleDamage(damage, combat.hp);
            damage = e.Mitigate(damage, origin ?? arena.Pos);
            bool core = e.kind == EnemyKind.Sentinel && e.wind > 0;
            if (core)
            {
                damage = RoundToInt(damage * scene.balance.coreMultiplier);
                if (!sword)
                    combat.Gain(scene.balance.coreEnergy);
            }

            e.loss += damage;
            combat.ShowDamage(e, damage, distance, core, perfect, sword);
            e.hp -= damage;
            e.hit = .115f + RailFX.Flight(distance);
            combat.hitMark = .12f;
            // Retire a defeated target from combat immediately. Its shell stays
            // visible until the slug arrives, even on a multi-target shot.
            if (distance >= 0)
                scene.fx.rail.Impact(e.t.position, distance, energy, e.hp <= 0 ? e.t.gameObject : null);
            else
                scene.fx.Burst(e.t.position, e.hp <= 0, e.hp <= 0 ? new Color(1, .65f, .09f) : PulseFX.Cyan);
            if (e.hp > 0)
                return;
            arena.kills++;
            if (!sword && !secondary)
                skills.Signal(SkillEvent.Kill, e.t.position, e);
            combat.Knockout(e, sword);
            arena.enemies.Remove(e);
            if (distance < 0)
            {
                scene.fx.Sound(2);
                Object.Destroy(e.t.gameObject);
            }
        }
    }
}
