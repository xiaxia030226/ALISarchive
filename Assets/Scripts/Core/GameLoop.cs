using UnityEngine;

namespace SkyDeck
{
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

        public void Tick(in GameInput frame)
        {
            TickBattle(frame);
            // Drain the queue only after attacks and enemy iteration have finished.
            skills.Resolve(effects, arena.clock, !arena.State.finished && !arena.State.loading && combat.Health.hp > 0);
            if (arena.State.finished && !arena.State.loading)
            {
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
            if (mode.HandleInput(frame))
                return;
            if (frame.Help)
                hud.ToggleHelp();
            Cursor.visible = arena.State.paused || arena.State.finished || !Application.isFocused;
            var input = frame.Battle;
            bool active = arena.State.Phase == GamePhase.Playing || arena.State.Phase == GamePhase.Ready;
            var time = arena.Time.Advance(frame.RealDelta, active, combat.Casting, arena.State.started || input.startsTraining);
            if (!active) return;
            float dt = time.Combat;
            combat.Advance(time);
            arena.State.AdvanceDamageBars(dt);
            arena.Feedback.Advance(time);
            scene.fx.Tick(dt);
            cameraRig.Scroll(frame.Scroll);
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
