using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    // 决定一帧能做哪些动作，协调移动、出招和支援。
    internal sealed class PlayerController
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        readonly SkillRuntime skills;
        readonly IBattleMode mode;
        readonly BattleCamera camera;
        public PlayerController(DeckBattle scene, BattleArena arena, PlayerModel combat, SkillRuntime skills, IBattleMode mode, BattleCamera camera, DamageResolver damage)
        {
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            this.skills = skills;
            this.mode = mode;
            this.camera = camera;
            view = new PlayerView(scene, arena, combat);
            weapons = new PlayerWeapons(scene, arena, combat, skills, mode, damage);
        }

        readonly PlayerWeapons weapons;
        Vector3 dashDir;
        readonly PlayerView view;
        public void ResetStride() => view.ResetStride();
        public void Tick(BattleInput input, Vector3 pointer, float dt, float real)
        {
            // 先扣本帧冷却，再接受操作，刚刚恢复的技能可以立即使用。
            combat.TickCooldowns(dt);
            weapons.Advance(dt);
            var move = input.move;
            camera.Follow(dt);
            var cursor = view.ProjectCursor(pointer);
            // 优先尝试必杀，成功后本帧禁止再进入冲刺和普通武器分支。
            if (input.sword && combat.power == 100 && combat.dodge <= 0 && !combat.Casting && mode.AllowSword)
                BeginSword(cursor);
            if (combat.Casting)
                move = Vector3.zero;
            else if (combat.dash <= 0 && input.dash)
            {
                dashDir = move.sqrMagnitude > .1f ? move : Flat(cursor - arena.Pos).normalized;
                if (dashDir.sqrMagnitude < .001f)
                    dashDir = combat.look;
                // 残响和极限闪避都要记住位移前的起点。
                combat.StartEvade(arena.Pos, dashDir);
            }

            if (combat.dodge > 0)
            {
                move = dashDir;
                view.Trail();
            }

            Vector3 step = move * (combat.dodge > 0 ? scene.balance.dashSpeed : scene.moveSpeed) * (combat.Weapon.charge > 0 && combat.dodge <= 0 ? .63f : 1) * dt;
            mode.Move(step);
            Vector3 toMouse = Flat(cursor - arena.Pos);
            if (arena.Chapter && combat.Weapon.windup > .15f) combat.Weapon.lockedTarget = cursor;
            if ((!combat.Casting || arena.Chapter && combat.Weapon.windup > .15f) && toMouse.sqrMagnitude > .025f)
                combat.look = toMouse.normalized;
            bool casting = combat.Casting;
            bool blast = casting && combat.Weapon.windup <= 0;
            if (!casting)
                combat.Weapon.UpdateCharge(dt, combat.CanCharge && input.charge, combat.loadout);
            // 松开已有蓄力独立触发，只有左键连射受普通射击间隔限制。
            var guide = (mode as ChapterFlow)?.Chapter.Guide;
            bool release = !casting && combat.Weapon.charge > 0 && !input.charge;
            bool shoot = casting ? blast : release || (combat.Weapon.shot <= 0 && combat.Weapon.charge <= 0 && input.fire && guide?.BlockFire != true);
            // 先采样射击姿势再读取实际枪口，避免移动时弹道落后动画一帧。
            view.Pose(dt, real, move, toMouse, shoot, blast);
            weapons.Pose();
            if (blast)
                weapons.Sword();
            else if (release)
            {
                weapons.Fire(combat.Weapon.charge);
                combat.Weapon.charge = 0;
                view.HideCharge();
            }
            else if (shoot)
                weapons.Fire(0);
            if (!casting && input.manual)
                skills.Signal(SkillEvent.Manual, arena.Pos + Vector3.up * .84f);
            if (!casting && combat.CanPulse && input.pulse && combat.pulse <= 0)
                weapons.Pulse();
        }

        void BeginSword(Vector3 target)
        {
            combat.power = 0;
            combat.Weapon.charge = combat.Weapon.fullAge = combat.evadeWindow = 0;
            // 单地图允许微调到发射前 0.15 秒。
            combat.Weapon.lockedTarget = target;
            if (Flat(target - arena.Pos).sqrMagnitude > .025f)
                combat.look = Flat(target - arena.Pos).normalized;
            combat.Weapon.windup = combat.Weapon.Windup;
            combat.Health.immune = Max(combat.Health.immune, .39f);
            view.BeginSword();
        }
    }
}
