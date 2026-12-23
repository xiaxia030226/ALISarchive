using System;
using System.Collections.Generic;

namespace SkyDeck
{
    // 保存当前计划的节点、跳转、冷却和编辑器预览历史。
    public sealed class SkillPlan
    {
        internal readonly SkillStep[] code;
        internal readonly float[] readyAt;
        internal readonly int root;
        public readonly SkillEvent trigger;
        public readonly SkillGraph asset;
        internal SkillPlan(SkillGraph source,SkillStep[] ops,int start){
            asset=source;trigger=source.trigger;root=start;code=ops;readyAt=new float[ops.Length];
        }
        internal void Reset(){
            Array.Clear(readyAt,0,readyAt.Length);
#if UNITY_EDITOR
            activations=0;
            foreach(var entry in history)entry?.Clear();
#endif
        }
#if UNITY_EDITOR
        public struct Trace{
            public int id;
            public bool passed;
            public int result;
        }
        // Bounded editor-only history allows inspecting a hit even if the next
        // automatic shot has already failed its cooldown check.
        const int HistorySize=12;
        readonly List<Trace>[] history=new List<Trace>[HistorySize];
        public int activations {get;private set;}
        public int FirstRun=>Math.Max(1,activations-HistorySize+1);
        public IReadOnlyList<Trace> History(int run)=>history[run%HistorySize];
        internal void BeginTrace(){
            int index=++activations%HistorySize;
            if(history[index]==null)history[index]=new List<Trace>(code.Length);
            history[index].Clear();
        }
        internal void Record(Trace trace)=>history[activations%HistorySize].Add(trace);
#endif
    }
}
