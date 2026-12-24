using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkyDeck
{
    [Serializable]
    public sealed class CoreDefinition
    {
        [Range(1,30), Tooltip("存档键。发布后不要改动或复用。")] public int id;
        public string title, source;
        public EnemyKind enemy;
        [Min(0)] public float cooldown;
        public bool requiresPower, hardware;
        public SkillGraph graph;

        public string Summary()
        {
            if (!graph) return "缺失技能图";
            var entry = graph.steps.Find(s => s.op == SkillOp.Trigger);
            var s = graph.steps.Find(node => node.id == entry.next);
            if (s == null) return graph.name;
            string desc = s.op switch
            {
                SkillOp.DelayedBlast => $"延迟 {s.seconds:0.##} 秒，半径 {s.radius:0.##}，造成 {s.amount} 伤害",
                SkillOp.RepairZone => $"生成 {s.seconds:0.##} 秒维修区，半径 {s.radius:0.##}，恢复 {s.amount} HP",
                SkillOp.Intercept => $"清除半径 {s.radius:0.##} 的普通弹，无法拦住激光与扫射",
                _ => graph.name
            };
            return desc + (s.next != 0 ? "  ·  后续效果" : "");
        }
    }

    public enum RuleUnlock { TestShot, TrialVictory, Always, ReadScene }
    public enum RuleEffect { SideShot, EchoBlast }
    [Flags] public enum Faction { Player = 1, Enemy = 2, Both = 3 }

    [Serializable]
    public sealed class RuleDefinition
    {
        [Tooltip("独立存档位，使用 1、2、4、8 等，不可重复。")] public int bit;
        public string title, source;
        [TextArea] public string description;
        public RuleUnlock unlock;
        [Tooltip("ReadScene 填已读剧情的存档编号。")] public int scene;
        public RuleEffect effect;
        public Faction sides;
        [Range(-90,90)] public float playerAngle, enemyAngle;
        [Min(.01f)] public float delay;
        public bool borrow;
        public bool Available(Progress state, bool trial) =>
            (trial && borrow) || unlock == RuleUnlock.Always ||
            (unlock == RuleUnlock.TestShot && state.book.tested) ||
            (unlock == RuleUnlock.TrialVictory && state.TrialWon) ||
            (unlock == RuleUnlock.ReadScene && state.book.Seen(scene));
    }

    public sealed class GameplayCatalog : ScriptableObject
    {
        [Header("行为核心 · 每种敌人一个掉落")]
        public CoreDefinition[] cores;
        [Header("全局 BUG · 独立叠加")]
        public RuleDefinition[] rules;
        public static GameplayCatalog Load() => Resources.Load<GameplayCatalog>("Chapter/Gameplay");
        public CoreDefinition Find(int id) => Array.Find(cores, c => c.id == id);
        public CoreDefinition DropFor(EnemyKind kind) => Array.Find(cores, c => c.enemy == kind);
        public string Title(int id) => Find(id)?.title ?? "空位";
        public int Mask(Progress state, bool trial)
        {
            int mask = 0;
            foreach (var r in rules) if (r.Available(state, trial)) mask |= r.bit;
            return mask;
        }
        public bool Validate(out string error) => Compile(null, out error);
        internal bool Compile(SkillPlan[] plans, out string error)
        {
            if (cores == null || rules == null || Array.Exists(cores, c => c == null) || Array.Exists(rules, r => r == null))
            { error = "核心或规则存在空配置"; return false; }
            var ids = new HashSet<int>();
            var drops = new HashSet<EnemyKind>();
            foreach (var c in cores)
            {
                if (c.id < 1 || c.id > 30 || !ids.Add(c.id) || !Enum.IsDefined(typeof(EnemyKind), c.enemy) || !drops.Add(c.enemy) || !c.graph || string.IsNullOrWhiteSpace(c.title) ||
                    !(c.cooldown >= 0 && c.cooldown <= 600))
                { error = $"核心 {c.title} 的编号、掉落、名称、冷却或技能图无效"; return false; }
                if (!c.graph.Compile(out var plan, out error))
                { error = $"{c.title} · {error}"; return false; }
                if (plan.code[plan.root].next < 0) { error = $"{c.title} 没有连接效果"; return false; }
                if (plans != null) plans[c.id] = plan;
            }
            if (Find(1) == null || Find(2) == null || Find(3) == null)
            { error = "必须保留首章存档编号 1、2、3"; return false; }
            int mask = 0;
            foreach (var r in rules)
            {
                if (r.bit <= 0 || (r.bit & (r.bit - 1)) != 0 || (mask & r.bit) != 0 ||
                    string.IsNullOrWhiteSpace(r.title) || (r.sides & Faction.Both) == 0 || (r.sides & ~Faction.Both) != 0 ||
                    !Enum.IsDefined(typeof(RuleEffect), r.effect) || !Enum.IsDefined(typeof(RuleUnlock), r.unlock) ||
                    (r.unlock == RuleUnlock.ReadScene && StoryRoutes.Load().ById(r.scene) == null) ||
                    (r.effect == RuleEffect.SideShot && !(Mathf.Abs(r.playerAngle) <= 90 && Mathf.Abs(r.enemyAngle) <= 90)) ||
                    (r.effect == RuleEffect.EchoBlast && !(r.delay > 0 && r.delay <= 60)))
                { error = $"规则 {r.title} 的存档位、名称、阵营、解锁条件或参数无效"; return false; }
                mask |= r.bit;
            }
            error = null;
            return true;
        }
    }
}
