using System.Collections.Generic;
using UnityEngine;

namespace SkyDeck
{
    // 根据装备挑选计划，记录事件，在帧末执行条件分支并防止递归。
    internal readonly struct SkillSignal
    {
        public readonly SkillEvent kind;
        public readonly Vector3 center;
        public readonly Enemy original;
        public SkillSignal(SkillEvent kind, Vector3 center, Enemy original)
        {
            this.kind = kind;
            this.center = center;
            this.original = original;
        }
    }

    internal interface ISkillHost
    {
        bool LowHealth(int percent);
        int ApplyEffect(SkillStep step, SkillSignal signal);
    }

    // Per battle, never shared between actors or stored on a ScriptableObject.
    internal sealed class SkillRuntime
    {
        readonly Dictionary<SkillGraph, SkillPlan> cache = new Dictionary<SkillGraph, SkillPlan>();
        readonly List<SkillPlan> active = new List<SkillPlan>();
        readonly List<SkillSignal> pending = new List<SkillSignal>();
        bool resolving;
#if UNITY_EDITOR
        public SkillPlan Preview { get; set; }
        public bool HasSkills => active.Count > 0 || Preview != null;
#else
        public bool HasSkills => active.Count > 0;
#endif
        public void Configure(SkillGraph[] permanent, ChipLoadout chips)
        {
            // 只刷新本次可用的计划，不清掉缓存中的冷却，避免换装绕过限制。
            active.Clear();
            if (permanent != null)
                foreach (var graph in permanent) Add(graph);
            if (chips == null) return;
            for (int i = 0; i < ChipCatalog.Count; i++)
                if (chips.Equipped(i)) Add(chips.Catalog[i].skill);
        }

        // Retain cooldowns across equipment switches, including unequip/re-equip.
        void Add(SkillGraph graph)
        {
            if (!graph) return;
            if (!cache.TryGetValue(graph, out var plan))
            {
                if (!graph.Compile(out plan, out var error))
                    Debug.LogWarning(graph.name + "  " + error, graph);
                cache.Add(graph, plan);
            }
            if (plan != null && !active.Contains(plan)) active.Add(plan);
        }

        public void Reset()
        {
            pending.Clear();
            foreach (var plan in cache.Values) plan?.Reset();
#if UNITY_EDITOR
            Preview?.Reset();
#endif
        }

        public void Signal(SkillEvent kind, Vector3 center, Enemy target = null)
        {
            // 效果结算期间不接收新事件，防止分裂伤害递归触发更多分裂。
            if (HasSkills && !resolving) pending.Add(new SkillSignal(kind, center, target));
        }

        public void Resolve(ISkillHost host, float clock, bool canAct)
        {
            if (pending.Count == 0) return;
            resolving = true;
            try
            {
                if (!canAct) return;
                foreach (var signal in pending)
                {
                    foreach (var plan in active)
                    {
#if UNITY_EDITOR
                        if (plan.asset == Preview?.asset) continue;
#endif
                        if (plan.trigger == signal.kind) Execute(host, clock, plan, signal);
                    }
#if UNITY_EDITOR
                    if (Preview?.trigger == signal.kind) Execute(host, clock, Preview, signal);
#endif
                }
            }
            finally
            {
                pending.Clear();
                resolving = false;
            }
        }

        internal static void Execute(ISkillHost host, float clock, SkillPlan plan, SkillSignal signal)
        {
#if UNITY_EDITOR
            plan.BeginTrace();
#endif
            for (int i = plan.root; i >= 0;)
            {
                var step = plan.code[i];
                bool pass = true;
                int result = 0;
                switch (step.op)
                {
                    case SkillOp.Trigger: break;
                    case SkillOp.Cooldown:
                        // 通过检查就写下一次可用时刻，后续即使找不到目标也不会退还冷却。
                        pass = clock >= plan.readyAt[i];
                        if (pass) plan.readyAt[i] = clock + step.seconds;
                        break;
                    case SkillOp.Chance: pass = Random.Range(0, 100) < step.amount; break;
                    case SkillOp.LowHealth: pass = host.LowHealth(step.amount); break;
                    default: result = host.ApplyEffect(step, signal); break;
                }
#if UNITY_EDITOR
                plan.Record(new SkillPlan.Trace { id = step.id, passed = pass, result = result });
#endif
                i = pass ? step.next : step.otherwise;
            }
        }
    }
}
