namespace SkyDeck
{
    // 组装同一局共享的模型、控制器、显示与模式，连接后再启动。
    internal static class GameBootstrap
    {
        public static GameLoop Build(DeckBattle scene, Expedition chapter, SkillRuntime skills)
        {
            var arena = new BattleArena(scene, chapter);
            scene.fx.prism = new PrismFX(scene.fx.transform, scene.view.transform, scene.orb, arena);
            var combat = new PlayerModel(scene.balance, scene.dashCooldown);
            // 先连接事件再启动模式，确保首次读档和装备刷新也能通知技能系统。
            CombatSkills.Connect(scene, arena, combat, skills);
            arena.Feedback = new CombatFeedbackView(scene, arena, combat);
            var cameraRig = new BattleCamera(scene.view, arena, combat);
            var encounters = new Encounters(scene, arena, combat);
            var damage = new DamageResolver(scene.balance, arena, combat, skills);
            var effects = new SkillExecution(scene.fx, arena, combat, damage);
            if (chapter) arena.Cores = new CoreRuntime(scene, arena, combat, damage, effects);
            // 冒险入口挂有 Expedition，独立训练场与它共用下方的玩家控制器和 HUD。
            IBattleMode mode = chapter ? new ChapterFlow(scene, arena, combat, encounters, cameraRig) : new TrainingFlow(scene, arena, combat, encounters, cameraRig);
            var controller = new PlayerController(scene, arena, combat, skills, mode, cameraRig, damage);
            var hud = new DeckHud(scene, arena, combat, (mode as ChapterFlow)?.Chapter,
                (mode as TrainingFlow)?.Training);
            mode.Begin();
            return new GameLoop(scene, arena, combat, skills, mode, cameraRig, controller, encounters, effects, hud);
        }
    }
}
