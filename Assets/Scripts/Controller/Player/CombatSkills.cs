namespace SkyDeck
{
    internal static class CombatSkills
    {
        public static void Connect(DeckBattle scene, BattleArena arena, PlayerModel player, SkillRuntime skills)
        {
            var events = player.Events;
            events.Reset += skills.Reset;
            events.Reset += arena.Time.ClearSlow;
            events.EquipmentChanged += () => skills.Configure(scene.skillGraphs, player.loadout);
            events.SlowMotion += arena.Time.SlowFor;
            events.PerfectDodge += () => skills.Signal(SkillEvent.PerfectDodge, arena.Pos + UnityEngine.Vector3.up * .84f);
        }
    }
}
