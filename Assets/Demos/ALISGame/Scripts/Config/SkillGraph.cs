using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkyDeck
{
    // 校验入口、参数、连线、循环和孤立节点，生成运行计划。
    public enum SkillEvent { NormalHit, ChargedHit, PerfectHit, Kill, PerfectDodge, Pulse, Manual, FullHit, Roll }
    public enum SkillOp { Trigger, Cooldown, Chance, LowHealth, Arc, Blast, Energy, Heal, DashRefund, ClearBullets, Ring, Split, DelayedBlast, RepairZone, Intercept }

    [Serializable]
    public sealed class SkillStep
    {
        public int id, next, otherwise;
        public Vector2 position;
        public SkillOp op;
        public int amount=12, jumps=2;
        public float radius=5, seconds=.6f;
        public Color color=new Color(.12f,.85f,1);
        public bool Branch=>op==SkillOp.Cooldown||op==SkillOp.Chance||op==SkillOp.LowHealth;
        public bool HasSeconds=>op==SkillOp.Cooldown||op==SkillOp.DashRefund||op==SkillOp.DelayedBlast||op==SkillOp.RepairZone;
        public bool HasRadius=>op==SkillOp.DelayedBlast||op==SkillOp.RepairZone||op==SkillOp.Intercept||op==SkillOp.Split||op==SkillOp.Arc||op==SkillOp.Blast||op==SkillOp.ClearBullets||op==SkillOp.Ring;
        public bool HasColor=>HasRadius&&op!=SkillOp.ClearBullets;
        public bool HasAmount=>op==SkillOp.DelayedBlast||op==SkillOp.RepairZone||op==SkillOp.Split||op==SkillOp.Chance||op==SkillOp.LowHealth||op==SkillOp.Arc||
            op==SkillOp.Blast||op==SkillOp.Energy||op==SkillOp.Heal;
        public SkillStep Copy()=>(SkillStep)MemberwiseClone();
    }

    [CreateAssetMenu(menuName="Sky Deck/技能图",fileName="NewSkill")]
    public sealed class SkillGraph : ScriptableObject
    {
        public SkillEvent trigger;
        public List<SkillStep> steps=new List<SkillStep>{
            new SkillStep{id=1,position=new Vector2(54,150),op=SkillOp.Trigger}
        };
        public const int Limit=64;
        static bool Valid(float v,float max)=>v>0&&v<=max;

        // Asset edges use persistent IDs. Resolve them once to array offsets and
        // keep execution state separate from the editable asset and other actors.
        public bool Compile(out SkillPlan plan,out string error){
            plan=null;
            if(!Enum.IsDefined(typeof(SkillEvent),trigger)){error="触发事件无效";return false;}
            if(steps==null||steps.Count==0||steps.Count>Limit){error="节点数必须在 1 至 64 之间";return false;}
            var index=new Dictionary<int,int>();
            int root=-1;
            for(int i=0;i<steps.Count;i++){
                var s=steps[i];
                if(s==null||s.id<=0||index.ContainsKey(s.id)){error="节点编号无效或重复";return false;}
                index.Add(s.id,i);
                if(!Enum.IsDefined(typeof(SkillOp),s.op)){error="未知节点类型";return false;}
                if(s.op==SkillOp.Trigger){
                    if(root>=0){error="只能有一个触发入口";return false;}
                    root=i;
                }
                if((s.HasAmount&&(s.amount<1||s.amount>(s.Branch?100:9999)))||
                    (s.HasRadius&&!Valid(s.radius,30))||(s.op==SkillOp.Arc&&(s.jumps<1||s.jumps>12))||
                    (s.HasSeconds&&!Valid(s.seconds,120))){
                    error="节点 #"+s.id+" 参数超出范围";return false;
                }
            }
            if(root<0){error="缺少触发入口";return false;}
            var code=new SkillStep[steps.Count];
            for(int i=0;i<steps.Count;i++){
                var s=code[i]=steps[i].Copy();
                if((s.next!=0&&!index.ContainsKey(s.next))||(s.otherwise!=0&&(!s.Branch||!index.ContainsKey(s.otherwise)))){
                    error="节点 #"+s.id+" 有无效连线";return false;
                }
                s.next=s.next==0?-1:index[s.next];
                s.otherwise=s.otherwise==0?-1:index[s.otherwise];
                if(s.next==root||s.otherwise==root){error="禁止连回触发入口";return false;}
                if(s.next<0&&(s.Branch||i==root)){error="请连接节点 #"+s.id+" 的主输出";return false;}
            }
            // 区分未访问、当前路径和已完成节点，既能拒绝环路，也允许两个分支汇合。
            var visited=new byte[code.Length];
            bool Visit(int i){
                if(i<0||visited[i]==2)return true;
                if(visited[i]==1)return false;
                visited[i]=1;
                if(!Visit(code[i].next)||!Visit(code[i].otherwise))return false;
                visited[i]=2;
                return true;
            }
            if(!Visit(root)){error="检测到循环连线，请断开回路";return false;}
            for(int i=0;i<code.Length;i++)if(visited[i]==0){
                error="节点 #"+code[i].id+" 未接入入口";return false;
            }
            plan=new SkillPlan(this,code,root);error=null;return true;
        }
    }
}
