namespace SkyDeck
{
    internal static class GameBootstrap
    {
        public static GameLoop Build(DeckBattle scene, Expedition chapter, SkillRuntime skills)
        {
            var arena = new BattleArena(scene, chapter);
            var combat = new PlayerModel(scene.balance, scene.dashCooldown);
            CombatSkills.Connect(scene, arena, combat, skills);
            arena.Feedback = new CombatFeedbackView(scene, arena, combat);
            var cameraRig = new BattleCamera(scene.view, arena, combat);
            var encounters = new Encounters(scene, arena, combat);
            var damage = new DamageResolver(scene.balance, arena, combat, skills);
            var effects = new SkillExecution(scene.fx, arena, combat, damage);
            IBattleMode mode = chapter ? new ChapterFlow(scene, arena, combat, encounters, cameraRig) : new TrainingFlow(scene, arena, combat, encounters, cameraRig);
            var controller = new PlayerController(scene, arena, combat, skills, mode, cameraRig, damage);
            var hud = new DeckHud(scene, arena, combat, (mode as ChapterFlow)?.Chapter,
                (mode as TrainingFlow)?.Training);
            mode.Begin();
            return new GameLoop(scene, arena, combat, skills, mode, cameraRig, controller, encounters, effects, hud);
        }
    }
}
