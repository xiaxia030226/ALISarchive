using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    internal sealed class BattleCamera
    {
        readonly Camera camera;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        public BattleCamera(Camera camera, BattleArena arena, PlayerModel combat)
        {
            this.camera = camera;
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
            camera.orthographicSize = Max(zoom, 5.5f / camera.aspect) * (1 - .18f * combat.closeUp);
            camera.transform.position = focus + Vector3.up * 1.28f - camera.transform.forward * 23 + camera.transform.right * (combat.shake * Sin(arena.clock * 156)) + camera.transform.up * (combat.shake * .56f * Cos(arena.clock * 198));
        }
    }
}
