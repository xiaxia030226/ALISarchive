namespace SkyDeck
{
    // 连接重置、换装、慢动作与技能系统，直接的闪避判定在玩家模型里。
    internal static class CombatSkills
    {
        public static void Connect(DeckBattle scene, BattleArena arena, PlayerModel player, SkillRuntime skills)
        {
            var events = player.Events;
            events.Reset += skills.Reset;
            events.Reset += arena.Time.ClearSlow;
            events.EquipmentChanged += () => skills.Configure(scene.skillGraphs, player.loadout);
            events.SlowMotion += arena.Time.SlowFor;
            events.Roll += _ => skills.Signal(SkillEvent.Roll, arena.Pos);
            events.PerfectDodge += () => skills.Signal(SkillEvent.PerfectDodge, arena.Pos + UnityEngine.Vector3.up * .84f);
        }
    }
}
