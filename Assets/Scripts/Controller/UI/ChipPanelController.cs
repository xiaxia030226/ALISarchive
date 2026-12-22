using static UnityEngine.Mathf;

namespace SkyDeck
{
    internal sealed class ChipPanelController
    {
        readonly PulseFX fx;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        readonly ChapterModel chapter;
        Progress State => chapter.State;

        public ChipPanelController(PulseFX fx, BattleArena arena, PlayerModel combat, ChapterModel chapter)
        {
            this.fx = fx;
            this.arena = arena;
            this.combat = combat;
            this.chapter = chapter;
        }

        public void GrantRewards()
        {
            int added = ChipProgression.Grant(State);
            if (added == 0) return;
            string names = "";
            for (int i = 5; i < ChipCatalog.Count; i++)
                if (State.Has(i, added)) names += (names.Length > 0 ? "、" : "") + arena.Chapter.chips[i].title;
            chapter.Tell("获得 " + names + "   ·   Tab 装备", 4);
        }

        public void HandleInput(in GameInput input)
        {
            if (input.Previous)
                chapter.chipPage = (chapter.chipPage + 2) % 3;
            if (input.Next)
                chapter.chipPage = (chapter.chipPage + 1) % 3;
            for (int i = 0; i < 5; i++)
            {
                if (!input.Slot(i)) continue;
                int id = chapter.chipPage * 5 + i;
                if (!combat.loadout.Toggle(id))
                {
                    chapter.chipHint = State.Has(id, State.found) ? "容量不足，请先卸下其他芯片" : "获取条件  ·  " + ChipProgression.Sources[id];
                    fx.Sound(2);
                    return;
                }
                CommitEquipment(arena.Chapter.chips[id].title + (State.Using(id) ? " 已装备" : " 已卸下"));
            }
            for (int i = 0; i < ChipProgression.Presets.Length; i++)
            {
                if (!input.Preset(i)) continue;
                if (!combat.loadout.TryPreset(ChipProgression.Presets[i]))
                {
                    chapter.chipHint = "需要完整芯片与足够容量，原搭配已保留";
                    fx.Sound(2);
                    return;
                }
                CommitEquipment("已切换至 " + ChipProgression.Styles[i] + " 搭配");
            }
        }

        void CommitEquipment(string hint)
        {
            combat.Health.hp = Min(combat.Health.hp, combat.MaxHealth);
            chapter.chipHint = hint;
            combat.RefreshSkills();
            fx.Sound(3);
            arena.Chapter.Save();
        }
    }
}
