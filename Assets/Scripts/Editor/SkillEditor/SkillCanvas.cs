using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace SkyDeck
{
    // 负责节点画布、端口、连接合法性和节点标记。
    internal static class SkillLabels
    {
        internal static readonly string[] Events={"普通射击命中","蓄力炮命中","完美蓄力命中","直接击破","极限闪避","释放脉冲 E","主动施放 G","满蓄力命中","翻滚起步"};
        internal static readonly string[] Ops={"触发事件","冷却检查","概率判断","低生命判断","连锁电弧","范围爆炸","回复能量","回复生命","返还闪避冷却","清除弹幕","扩散光环","分裂弹","延迟爆破","维修区","近身拦截"};
        internal static readonly string[] Help={
            "命中和击破以目标为中心，闪避、E 和 G 以角色为中心。完美蓄力也属于蓄力命中。Q 不派发命中和击破事件。",
            "首次通过后进入冷却。冷却期间可连接另一条分支，留空则结束。",
            "每次触发独立判定。未通过时可执行另一条分支。",
            "当前生命比例小于或等于阈值时通过。",
            "每跳寻找最近的可见敌人，跳过原目标和已命中的敌人。",
            "对事件中心范围内的敌人造成伤害。墙壁会阻挡爆炸。",
            "恢复光之剑能量，上限 100。","立即回复生命，不超过当前上限。",
            "减少正在计时的翻滚冷却，不能预存。","销毁范围内可见的敌方弹丸。",
            "在事件中心播放地面光环，不产生伤害。","向附近两个不同的可见目标发射小型弹丸，不会再次触发技能。",
            "预警后在原地爆炸。冒险中可触发延迟重演。","受伤后进入范围可回复一次生命。","清除落点附近的普通弹，无法拦截激光和扫射。"
        };
        internal static string Summary(SkillGraph graph,SkillStep s){
            switch(s.op){
                case SkillOp.Trigger:return Events[(int)graph.trigger];
                case SkillOp.Cooldown:return s.seconds.ToString("0.##")+" 秒";
                case SkillOp.Chance:return s.amount+"% 概率";
                case SkillOp.LowHealth:return "HP ≤ "+s.amount+"%";
                case SkillOp.Arc:return s.jumps+" 跳   ·   "+s.amount+" 伤害   ·   "+s.radius.ToString("0.#")+" m";
                case SkillOp.Split:case SkillOp.Blast:return s.amount+" 伤害   ·   "+s.radius.ToString("0.#")+" m";
                case SkillOp.Heal:case SkillOp.Energy:return "+ "+s.amount;
                case SkillOp.DelayedBlast:case SkillOp.RepairZone:return $"{s.seconds:0.##} 秒 · {s.radius} m · {s.amount}";
                case SkillOp.Intercept:return $"半径 {s.radius} m";
                case SkillOp.DashRefund:return "− "+s.seconds.ToString("0.##")+" 秒";
                default:return "半径   "+s.radius.ToString("0.#")+" m";
            }
        }
        internal static readonly Color Cyan=new Color32(79,222,242,255),Gold=new Color32(255,193,99,255),
            Mint=new Color32(113,241,176,255),Purple=new Color32(178,159,255,255);
        internal static Color Accent(SkillOp op)=>op==SkillOp.Trigger?Cyan:op<=SkillOp.LowHealth?Gold:
            op==SkillOp.Arc||op==SkillOp.Blast||op==SkillOp.Ring?Purple:Mint;
    }

    internal sealed class SkillCard : Node
    {
        internal readonly SkillStep step;
        internal readonly Port input,output,alternate;
        readonly Label summary,badge;
        readonly VisualElement stripe;
        readonly Action<SkillStep> select;
        internal SkillCard(SkillGraph graph,SkillStep step,Action<SkillStep> select){
            this.step=step;this.select=select;
            capabilities&=~(Capabilities.Copiable|Capabilities.Renamable);
            style.width=205;
            title=SkillLabels.Ops[(int)step.op];
            titleContainer.style.backgroundColor=(Color)new Color32(36,48,67,255);
            badge=new Label("#"+step.id);
            badge.style.color=SkillLabels.Accent(step.op);badge.style.marginRight=9;
            badge.style.unityTextAlign=TextAnchor.MiddleCenter;badge.style.alignSelf=Align.Center;
            titleContainer.Add(badge);
            stripe=new VisualElement();stripe.style.height=3;mainContainer.Insert(0,stripe);
            summary=new Label();summary.style.unityTextAlign=TextAnchor.MiddleCenter;
            summary.style.height=30;summary.style.color=(Color)new Color32(207,224,249,255);
            extensionContainer.Add(summary);
            if(step.op==SkillOp.Trigger)capabilities&=~Capabilities.Deletable;
            else input=MakePort(Direction.Input,"输入",SkillLabels.Cyan);
            output=MakePort(Direction.Output,step.Branch?"通过":"执行",SkillLabels.Mint);
            if(step.Branch)alternate=MakePort(Direction.Output,"否则",SkillLabels.Gold);
            SetPosition(new Rect(step.position,new Vector2(205,124)));
            RefreshPorts();RefreshExpandedState();RefreshText(graph);Mark(false,true);
        }
        Port MakePort(Direction direction,string label,Color color){
            bool incoming=direction==Direction.Input;
            var port=InstantiatePort(Orientation.Horizontal,direction,incoming?Port.Capacity.Multi:Port.Capacity.Single,typeof(SkillStep));
            port.portName=label;port.portColor=color;
            (incoming?inputContainer:outputContainer).Add(port);
            return port;
        }
        internal void RefreshText(SkillGraph graph){summary.text=SkillLabels.Summary(graph,step);}
        internal void Mark(bool active,bool passed){
            var color=active?(passed?SkillLabels.Mint:SkillLabels.Gold):SkillLabels.Accent(step.op);
            stripe.style.backgroundColor=color;
            badge.style.color=color;
            badge.text=active?(passed?"执行":"未通过"):"#"+step.id;
            titleContainer.style.backgroundColor=(Color)(active?(passed?new Color32(22,86,79,255):new Color32(98,67,33,255)):new Color32(36,48,67,255));
        }
        public override void OnSelected(){base.OnSelected();select(step);}
    }

    internal sealed class SkillCanvas : GraphView
    {
        readonly SkillGraph graph;
        readonly Action<SkillStep> select;
        readonly Action changed;
        internal readonly Dictionary<int,SkillCard> cards=new Dictionary<int,SkillCard>();
        internal SkillCanvas(SkillGraph graph,Action<SkillStep> select,Action changed){
            this.graph=graph;this.select=select;this.changed=changed;
            style.flexGrow=1;
            SetupZoom(.3f,1.6f);
            this.AddManipulator(new ContentDragger());
            this.AddManipulator(new SelectionDragger());
            this.AddManipulator(new RectangleSelector());
            var grid=new VisualElement{pickingMode=PickingMode.Ignore};
            grid.style.backgroundColor=(Color)new Color32(17,23,34,255);
            grid.generateVisualContent+=DrawGrid;
            viewTransformChanged+=_=>grid.MarkDirtyRepaint();
            Insert(0,grid);grid.StretchToParentSize();
            foreach(var s in graph.steps)AddCard(s);
            foreach(var card in cards.Values){
                Link(card.output,card.step.next);
                Link(card.alternate,card.step.otherwise);
            }
            graphViewChanged=Changed;
        }
        void DrawGrid(MeshGenerationContext context){
            var p=context.painter2D;
            Vector3 origin=viewTransform.position;
            float pitch=32*viewTransform.scale.x;
            if(pitch<=0)return;
            for(int n=0;n<2;n++){
                float step=n==0?pitch:pitch*5;
                p.lineWidth=1;p.strokeColor=n==0?new Color32(26,34,48,255):new Color32(34,45,60,255);
                p.BeginPath();
                for(float x=Mathf.Repeat(origin.x,step);x<layout.width;x+=step){
                    p.MoveTo(new Vector2(x,0));p.LineTo(new Vector2(x,layout.height));
                }
                for(float y=Mathf.Repeat(origin.y,step);y<layout.height;y+=step){
                    p.MoveTo(new Vector2(0,y));p.LineTo(new Vector2(layout.width,y));
                }
                p.Stroke();
            }
        }
        void AddCard(SkillStep s){
            var card=new SkillCard(graph,s,select);
            cards.Add(s.id,card);AddElement(card);
        }
        void Link(Port port,int id){
            if(port!=null&&cards.TryGetValue(id,out var target)&&target.input!=null)AddElement(port.ConnectTo(target.input));
        }
        internal void InsertStep(SkillOp op,Vector2 at){
            if(graph.steps.Count>=SkillGraph.Limit)return;
            Undo.RecordObject(graph,"添加技能节点");
            while(graph.steps.Any(n=>(n.position-at).sqrMagnitude<900))at+=new Vector2(36,36);
            var s=new SkillStep{id=graph.steps.Max(n=>n.id)+1,op=op,position=at};
            if(s.Branch)s.amount=50;
            graph.steps.Add(s);AddCard(s);ClearSelection();AddToSelection(cards[s.id]);changed();
        }
        internal Vector2 Center=>contentViewContainer.WorldToLocal(worldBound.center)-new Vector2(102,60);
        public override void BuildContextualMenu(ContextualMenuPopulateEvent evt){
            var at=contentViewContainer.WorldToLocal(evt.mousePosition);
            foreach(SkillOp op in Enum.GetValues(typeof(SkillOp))){
                if(op==SkillOp.Trigger)continue;
                evt.menu.AppendAction("添加节点/"+SkillLabels.Ops[(int)op],_=>InsertStep(op,at));
            }
            evt.menu.AppendSeparator();base.BuildContextualMenu(evt);
        }
        public override List<Port> GetCompatiblePorts(Port from,NodeAdapter adapter){
            var choices=new List<Port>();
            foreach(var p in ports.ToList()){
                if(p.node==from.node||p.direction==from.direction)continue;
                var start=(SkillCard)(from.direction==Direction.Output?from.node:p.node);
                var end=(SkillCard)(from.direction==Direction.Output?p.node:from.node);
                if(!Reaches(end.step.id,start.step.id,new HashSet<int>()))choices.Add(p);
            }
            return choices;
        }
        // 新连线若能从终点绕回起点，就会构成循环。
        bool Reaches(int id,int target,HashSet<int> seen){
            if(id==target)return true;
            if(!cards.TryGetValue(id,out var c)||!seen.Add(id))return false;
            return Reaches(c.step.next,target,seen)||Reaches(c.step.otherwise,target,seen);
        }
        static void Assign(Edge edge,int target){
            var card=(SkillCard)edge.output.node;
            if(edge.output==card.alternate)card.step.otherwise=target;else card.step.next=target;
        }
        GraphViewChange Changed(GraphViewChange change){
            Undo.RecordObject(graph,"修改技能图");
            if(change.elementsToRemove!=null){
                foreach(var edge in change.elementsToRemove.OfType<Edge>())Assign(edge,0);
                foreach(var card in change.elementsToRemove.OfType<SkillCard>()){
                    graph.steps.Remove(card.step);cards.Remove(card.step.id);
                    foreach(var s in graph.steps){
                        if(s.next==card.step.id)s.next=0;
                        if(s.otherwise==card.step.id)s.otherwise=0;
                    }
                    select(null);
                }
            }
            if(change.edgesToCreate!=null)
                foreach(var edge in change.edgesToCreate)Assign(edge,((SkillCard)edge.input.node).step.id);
            if(change.movedElements!=null)
                foreach(var card in change.movedElements.OfType<SkillCard>())card.step.position=card.GetPosition().position;
            changed();return change;
        }
    }
}
