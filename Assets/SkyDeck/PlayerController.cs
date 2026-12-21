using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    internal sealed class PlayerController
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly CombatSkills combat;
        readonly SkillRuntime skills;
        readonly IBattleMode mode;
        readonly BattleCamera camera;
        public PlayerController(DeckBattle scene, BattleArena arena, CombatSkills combat, SkillRuntime skills, IBattleMode mode, BattleCamera camera, DamageResolver damage)
        {
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            this.skills = skills;
            this.mode = mode;
            this.camera = camera;
            support = new ChipSupport(scene, arena, combat, damage);
            weapons = new PlayerWeapons(scene, arena, combat, skills, mode, damage);
        }

        readonly ChipSupport support;
        readonly PlayerWeapons weapons;
        Vector3 dashDir;
        float stride;
        public void ResetStride() => stride = 0;
        public void Tick(BattleInput input, float dt, float real)
        {
            combat.TickCooldowns(dt);
            var move = input.move;
            camera.Follow(dt);
            var ray = scene.view.ScreenPointToRay(Input.mousePosition);
            var cursor = ray.GetPoint((.84f - ray.origin.y) / ray.direction.y);
            if (input.sword && combat.power == 100 && combat.dodge <= 0 && !combat.Casting && mode.AllowSword)
                BeginSword(cursor);
            if (combat.Casting)
                move = Vector3.zero;
            else if (combat.dash <= 0 && input.dash)
            {
                dashDir = move.sqrMagnitude > .1f ? move : Flat(cursor - arena.Pos).normalized;
                if (dashDir.sqrMagnitude < .001f)
                    dashDir = combat.look;
                support.OnDash();
                combat.StartEvade(dashDir);
                combat.dodge = scene.balance.dashDuration;
                combat.dash = combat.DashLimit;
                combat.immune = Max(combat.immune, scene.balance.dashImmunity);
                scene.fx.Sound(3);
                scene.fx.Ring(arena.Pos + Vector3.up * .045f, 1.65f, PulseFX.Cyan);
            }

            if (combat.dodge > 0)
            {
                move = dashDir;
                scene.fx.Dot(arena.Pos + Vector3.up * .28f, .16f, PulseFX.Cyan, .16f);
            }

            Vector3 step = move * (combat.dodge > 0 ? scene.balance.dashSpeed : scene.moveSpeed) * (combat.charge > 0 && combat.dodge <= 0 ? .63f : 1) * dt;
            mode.Move(step);
            Vector3 toMouse = Flat(cursor - arena.Pos);
            if (!combat.Casting && toMouse.sqrMagnitude > .025f)
                combat.look = toMouse.normalized;
            stride += dt * move.magnitude * 15;
            bool casting = combat.Casting;
            bool blast = casting && combat.windup <= 0;
            if (!casting)
                combat.UpdateCharge(dt, combat.CanCharge && input.charge);
            bool release = !casting && combat.charge > 0 && !input.charge;
            bool shoot = casting ? blast : release || (combat.shot <= 0 && combat.charge <= 0 && input.fire);
            float poseCharge = casting ? 1 - combat.windup / combat.Windup : combat.charge;
            scene.player.Pose(casting ? real : dt, arena.clock, stride, move, combat.kick, poseCharge, shoot);
            if (casting)
                toMouse = Flat(combat.lockedTarget - arena.Pos);
            // Compensate for the animated weapon offset without turning the body as the gun swings during a run.
            float offset = shoot || casting || combat.charge > 0 ? scene.player.MuzzleOffset : .265f;
            scene.player.transform.rotation = Quaternion.LookRotation(combat.look) * Quaternion.Euler(0, -Asin(Clamp(offset / Max(1.4f, toMouse.magnitude), -1, 1)) * Rad2Deg, 0);
            scene.player.AnimateRoll(dt);
            scene.orb.gameObject.SetActive(poseCharge > 0 && !blast);
            scene.orb.position = scene.player.Muzzle;
            scene.orb.localScale = Vector3.one * (.09f + poseCharge * (casting ? .57f : .25f) + .03f * Sin(arena.clock * 28));
            if (blast)
                weapons.Sword();
            else if (release)
            {
                weapons.Fire(combat.charge);
                combat.charge = 0;
                scene.orb.gameObject.SetActive(false);
            }
            else if (shoot)
                weapons.Fire(0);
            if (!casting && input.manual)
                skills.Signal(SkillEvent.Manual, arena.Pos + Vector3.up * .84f);
            if (!casting && combat.CanPulse && input.pulse && combat.pulse <= 0)
                weapons.Pulse();
            support.Tick(dt);
        }

        void BeginSword(Vector3 target)
        {
            combat.power = 0;
            combat.charge = combat.fullAge = combat.evadeWindow = 0;
            combat.lockedTarget = target;
            if (Flat(target - arena.Pos).sqrMagnitude > .025f)
                combat.look = Flat(target - arena.Pos).normalized;
            combat.windup = combat.Windup;
            combat.immune = Max(combat.immune, .39f);
            scene.player.ResetPose();
            scene.fx.Sound(7);
            scene.fx.Sigil(arena.Pos, combat.Windup * .18f);
        }
    }
}
