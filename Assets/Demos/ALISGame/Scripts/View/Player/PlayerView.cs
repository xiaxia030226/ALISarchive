using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    // 由相机投影取得目标，应用瞄准补偿、翻滚和蓄力球显示。
    // Pose the weapon before reading its animated muzzle for this frame's shot.
    internal sealed class PlayerView
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        float stride,footstep;

        public PlayerView(DeckBattle scene, BattleArena arena, PlayerModel combat)
        {
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            combat.Events.Roll += BeginRoll;
        }

        public void ResetStride() => stride = 0;

        public Vector3 ProjectCursor(Vector3 pointer)
        {
            // 将屏幕指针投到与武器等高的平面，得到本帧世界坐标瞄准点。
            var ray = scene.view.ScreenPointToRay(pointer);
            return ray.GetPoint((.84f - ray.origin.y) / ray.direction.y);
        }

        void BeginRoll(Vector3 direction)
        {
            scene.player.BeginRoll(direction);
            scene.fx.Sound(3);
            scene.fx.Ring(arena.Pos + Vector3.up * .045f, 1.65f, PulseFX.Cyan);
        }

        public void Trail() => scene.fx.Dot(arena.Pos + Vector3.up * .28f, .16f, PulseFX.Cyan, .16f);
        public void HideCharge() => scene.orb.gameObject.SetActive(false);

        public void BeginSword()
        {
            scene.player.ResetPose();
            scene.fx.Sound(7);
            scene.fx.Sigil(arena.Pos, combat.Weapon.Windup * .18f);
        }

        public void Pose(float dt, float real, Vector3 move, Vector3 toMouse, bool shoot, bool blast)
        {
            if(arena.Chapter && move.sqrMagnitude>.1f && combat.dodge<=0 && (footstep-=dt)<=0)
            {
                scene.fx.Step();
                footstep=.29f;
            }
            stride += dt * move.magnitude * 15;
            bool casting = combat.Casting;
            float poseCharge = casting ? 1 - combat.Weapon.windup / combat.Weapon.Windup : combat.Weapon.charge;
            scene.player.Pose(casting ? real : dt, arena.clock, stride, move, combat.kick, poseCharge, shoot);
            if (casting)
                toMouse = Flat(combat.Weapon.lockedTarget - arena.Pos);
            // Compensate for the animated weapon offset without turning the body as the gun swings during a run.
            // 补偿枪口相对角色中心的横向偏移，避免近距离瞄准出现明显偏差。
            float offset = shoot || casting || combat.Weapon.charge > 0 ? scene.player.MuzzleOffset : .265f;
            scene.player.transform.rotation = Quaternion.LookRotation(combat.look) * Quaternion.Euler(0, -Asin(Clamp(offset / Max(1.4f, toMouse.magnitude), -1, 1)) * Rad2Deg, 0);
            scene.player.AnimateRoll(dt);
            scene.orb.gameObject.SetActive(poseCharge > 0 && !blast);
            scene.orb.position = scene.player.Muzzle;
            scene.orb.localScale = Vector3.one * (.09f + poseCharge * (casting ? .57f : .25f) + .03f * Sin(arena.clock * 28));
        }
    }
}
