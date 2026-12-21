using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    internal sealed class BattleCamera
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly CombatSkills combat;
        public BattleCamera(DeckBattle scene, BattleArena arena, CombatSkills combat)
        {
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
        }

        Vector3 focus;
        float zoom = 5.15f;
        public void Scroll(float delta) => zoom = Clamp(zoom - delta * .42f, 3.25f, 6.1f);
        public void Reset(float offset)
        {
            focus = arena.Pos + Vector3.right * offset;
            Follow(0);
        }

        public void Follow(float dt)
        {
            var goal = arena.Pos + combat.look * 1.32f;
            goal.z = arena.Chapter ? Clamp(goal.z, -4.25f, 8.8f) : Clamp(goal.z * .7f, -3.45f, 3.45f);
            goal.x = Clamp(goal.x, -11.7f, 11.7f);
            focus = Vector3.Lerp(focus, goal, 1 - Exp(-6 * dt));
            scene.view.orthographicSize = Max(zoom, 5.5f / scene.view.aspect) * (1 - .18f * combat.closeUp);
            scene.view.transform.position = focus + Vector3.up * 1.28f - scene.view.transform.forward * 23 + scene.view.transform.right * (combat.shake * Sin(arena.clock * 156)) + scene.view.transform.up * (combat.shake * .56f * Cos(arena.clock * 198));
        }
    }
}
