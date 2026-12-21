using System;
using UnityEngine;

namespace SkyDeck
{
    [Serializable]
    public sealed class ChipDefinition
    {
        public string title;
        [Min(1)] public int cost;
        [Tooltip("装备期间附加的技能，可留空。")] public SkillGraph skill;
        public ChipDefinition(string title, int cost = 1)
        {
            this.title = title;
            this.cost = cost;
        }
    }

    [CreateAssetMenu(menuName = "Sky Deck/芯片配置")]
    public sealed class ChipCatalog : ScriptableObject
    {
        // IDs are shared by save bits, cache stations and number keys. Never reorder them.
        public const int Armor = 0, Rounds = 1, Charge = 2, Pulse = 3, Dash = 4, Count = 5;
        [Min(1)] public int capacity = 3;
        public ChipDefinition armor = new ChipDefinition("强化装甲");
        [Min(0)] public int healthBonus = 30;
        public ChipDefinition rounds = new ChipDefinition("超导弹头", 2);
        [Min(0)] public int damageBonus = 5;
        public ChipDefinition charge = new ChipDefinition("快速充能");
        [Range(0, 99)] public int chargeReduction = 30;
        public ChipDefinition pulse = new ChipDefinition("脉冲增幅");
        [Min(0)] public int pulseIncrease = 35;
        public ChipDefinition dash = new ChipDefinition("快速推进");
        [Range(0, 99)] public int dashReduction = 35;

        public ChipDefinition this[int id] => id switch
        {
            Armor => armor, Rounds => rounds, Charge => charge, Pulse => pulse, Dash => dash,
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };

        public string Effect(int id) => id switch
        {
            Armor => $"生命上限 +{healthBonus}",
            Rounds => $"普通射击伤害 +{damageBonus}",
            Charge => $"蓄力时间缩短 {chargeReduction}%",
            Pulse => $"脉冲半径 +{pulseIncrease}%",
            Dash => $"冲刺冷却缩短 {dashReduction}%",
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
    }
}
