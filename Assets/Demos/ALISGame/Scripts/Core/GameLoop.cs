using UnityEngine;

namespace SkyDeck
{
    // 确定先后次序，结算只执行一次，保留每帧界面绘制。
    internal sealed class GameLoop
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        readonly SkillRuntime skills;
        readonly IBattleMode mode;
        readonly BattleCamera cameraRig;
        readonly PlayerController controller;
        readonly Encounters encounters;
        readonly SkillExecution effects;
        readonly DeckHud hud;
        bool settled;

        public GameLoop(DeckBattle scene, BattleArena arena, PlayerModel combat, SkillRuntime skills,
            IBattleMode mode, BattleCamera cameraRig, PlayerController controller, Encounters encounters,
            SkillExecution effects, DeckHud hud)
        {
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            this.skills = skills;
            this.mode = mode;
            this.cameraRig = cameraRig;
            this.controller = controller;
            this.encounters = encounters;
            this.effects = effects;
            this.hud = hud;
        }

        public MenuCommand MenuInput() => hud.MenuInput();

        public void Tick(in GameInput frame)
        {
            bool reading = mode is ChapterFlow flow && flow.Chapter.Guide.Playing;
            TickBattle(frame);
            if (reading || arena.State.paused || (mode is ChapterFlow chapter && chapter.Chapter.Guide.Playing))
            {
                Cursor.visible = true;
                hud.DrawHud(frame.Pointer);
                return;
            }
            // Drain the queue only after attacks and enemy iteration have finished.
            // 附加击杀发生在清场检查之后，下一帧才会被波次系统识别。
            skills.Resolve(effects, arena.clock, !arena.State.finished && !arena.State.loading && combat.Health.hp > 0);
            if (arena.State.finished && !arena.State.loading)
            {
                // 清场只做一次，之后每帧仍要推进胜负姿势并绘制菜单。
                if (!settled)
                    Settle();
                scene.player.Finish(combat.Health.hp > 0, frame.FinishDelta);
            }
            else
                settled = false;
            hud.DrawHud(frame.Pointer);
        }

        void TickBattle(in GameInput frame)
        {
            // 交互、加载或菜单占用本帧时，只跳过战斗部分，外层仍负责界面刷新。
            if (mode.HandleInput(frame))
                return;
            if (frame.Help)
                hud.ToggleHelp();
            Cursor.visible = arena.State.paused || arena.State.finished || !Application.isFocused;
            var input = frame.Battle;
            bool active = arena.State.Phase == GamePhase.Playing || arena.State.Phase == GamePhase.Ready;
            // 在玩家出招前确定倍率，本帧触发的闪避或必杀从下一帧开始减速。
            var time = arena.Time.Advance(frame.RealDelta, active, combat.Casting, arena.State.started || input.startsTraining);
            if (!active) return;
            float dt = time.Combat;
            combat.Advance(time);
            arena.State.AdvanceDamageBars(dt);
            arena.Feedback.Advance(time);
            scene.fx.Tick(dt);
            cameraRig.Scroll(frame.Scroll);
            // 训练待机只更新姿势与悬浮，不允许敌人行动，也不累计成绩用时。
            if (!arena.State.started && !input.startsTraining)
            {
                scene.player.Pose(dt, arena.clock, 0, Vector3.zero, 0, 0, false);
                cameraRig.Follow(0);
                foreach (var e in arena.enemies)
                    encounters.Hover(e, dt);
                return;
            }

            if (!arena.State.started)
                controller.ResetStride();
            arena.State.started = true;
            controller.Tick(input, frame.Pointer, dt, time.Active);
            if (!arena.Chapter) effects.Fields.Tick(dt);
            mode.Tick(dt);
        }

        void Settle()
        {
            combat.ResetCombat(combat.Health.hp <= 0);
            settled = true;
            combat.shake = combat.Weapon.charge = 0;
            scene.orb.gameObject.SetActive(false);
            arena.ClearRounds();
            scene.fx.Clear();
            cameraRig.Follow(0);
        }
    }
}
