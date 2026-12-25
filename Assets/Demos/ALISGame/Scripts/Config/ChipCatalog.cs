using System;
using UnityEngine;

namespace SkyDeck
{
    // 定义编号、名称、成本、技能资产、属性参数与说明。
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
        public const int Armor = 0, Rounds = 1, Charge = 2, Pulse = 3, Dash = 4;
        public const int Split = 5, Arc = 6, Overload = 7, Drone = 8, Echo = 9, Recycle = 10,
            Shield = 11, Glass = 12, Reload = 13, Heart = 14, Count = 15;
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

        [Header("特殊芯片")]
        public ChipDefinition split = new ChipDefinition("分裂弹芯", 2);
        public ChipDefinition arc = new ChipDefinition("连锁电弧", 2);
        public ChipDefinition overload = new ChipDefinition("过载核心", 2);
        public ChipDefinition drone = new ChipDefinition("浮游支援", 3);
        public ChipDefinition echo = new ChipDefinition("闪避残响");
        public ChipDefinition recycle = new ChipDefinition("能量回收");
        public ChipDefinition shield = new ChipDefinition("紧急护盾", 2);
        public ChipDefinition glass = new ChipDefinition("玻璃大炮", 2);
        public ChipDefinition reload = new ChipDefinition("完美装填");
        public ChipDefinition heart = new ChipDefinition("勇者之心", 2);
        [Min(1)] public int droneDamage = 24, echoDamage = 36;
        [Min(.1f)] public float droneInterval = .72f, shieldDuration = 4;
        [Min(1)] public int shieldPoints = 45;
        [Range(0, 90)] public int healthPenalty = 25;
        [Min(0)] public float glassBonus = .3f, heartBonus = .65f, extraWindow = .18f;

        public ChipDefinition this[int id] => id switch
        {
            Armor => armor, Rounds => rounds, Charge => charge, Pulse => pulse, Dash => dash,
            Split => split, Arc => arc, Overload => overload, Drone => drone, Echo => echo,
            Recycle => recycle, Shield => shield, Glass => glass, Reload => reload, Heart => heart,
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };

        public string Effect(int id) => id switch
        {
            Armor => $"生命上限 +{healthBonus}",
            Rounds => $"普通射击伤害 +{damageBonus}",
            Charge => $"蓄力时间缩短 {chargeReduction}%",
            Pulse => $"脉冲半径 +{pulseIncrease}%",
            Dash => $"冲刺冷却缩短 {dashReduction}%",
            Split => "普通命中向另外两个目标分裂",
            Arc => "普通命中后电弧在敌人间跳跃",
            Overload => "满蓄力命中引发范围爆炸",
            Drone => $"跟随无人机每 {droneInterval:0.##} 秒自动射击",
            Echo => $"冲刺留下残影，延迟造成 {echoDamage} 点范围伤害",
            Recycle => "直接击破敌人时额外回复必杀能量",
            Shield => $"生命降至 35% 时获得 {shieldPoints} 点护盾，每区一次",
            Glass => $"伤害 +{glassBonus:0%}，生命上限 −{healthPenalty}",
            Reload => $"完美蓄力窗口延长 {extraWindow:0.##} 秒",
            Heart => $"生命越低伤害越高，最高 +{heartBonus:0%}",
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
    }
}
