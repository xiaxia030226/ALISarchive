using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    public sealed partial class DeckBattle
    {
        string Objective(){
            if(State.complete)return State.Count(State.found)==5?"全芯片收集完成":"自由探索   ·   找齐五枚芯片";
            if(Area==7)return "前往喷泉旁的通讯台";
            if(State.dash){
                if(Area==1)return State.Has(1,State.gates)?"穿过北侧通道前往广场":"靠近北侧电网，向前冲刺";
                if(Area==6||Area==0)return Area==6?"南侧升降梯直达开发部":"向东返回教学楼屋顶";
                return "返回屋顶，向北穿过电网";
            }
            if(Area==6)return State.won?"拾取冲刺核心":"消灭安保机及其增援";
            if(!State.Clear(Area))return "清除敌机   "+(batch+1)+" / "+Groups;
            if(Area==2&&!State.Has(7,State.gates))return "前往南侧仓库寻找供电模块";
            if(Area==3)return State.Has(7,State.gates)?"原路返回训练场":"取走东侧供电模块";
            if(Area==4&&!BridgeOn)return "射击黄色电源开关   "+(State.Has(5,State.gates)||State.Has(6,State.gates)?"1":"0")+" / 2";
            return Area==5?"维修存档后，向东挑战守卫":"沿蓝色信标向东前进";
        }
        string Caption(Station s){
            switch(s.type){
                case Device.Exit:case Device.Lift:return Sector.Titles[s.id];
                case Device.Clinic:return "维修 / 存档";
                case Device.Cache:return "芯片箱";
                case Device.Core:return "电磁冲刺";
                case Device.Archive:return "供电模块";
                case Device.Console:return "发送信号";
                case Device.Switch:return "射击";
                case Device.Barrier:return Area==1?(State.dash?"空格  冲刺":"冲刺电网"):Area==3?"蓄力击破":"E  脉冲";
                default:return "";
            }
        }
        void Sight(Enemy e){
            if(e.aim.sqrMagnitude<.1f)return;
            var a=Pixel(e.t.position);
            var b=Pixel(e.t.position+e.aim*24);
            var line=b-a;
            float angle=Atan2(line.y,line.x)*Rad2Deg;
            var mid=(a+b)/2;
            Take<Image>(mid.x-line.magnitude*.5f,mid.y-2,line.magnitude,4,new Color(1,.12f,.25f,.72f),angle);
        }
        void BossBar(Enemy e){
            if(e.timer<.82f&&e.wind<=0&&e.rush<=0&&sweep<=0)Sight(e);
            float x=uiWidth*.5f-233;
            Panel(x,22,466,58,Red);
            Text("巡航守卫    /    0"+stage+(e.wind>0?"    核心暴露！":e.rush>0?"    冲撞！":sweep>0?"    扫射！":""),x,24,466,33,18,e.wind>0?Amber:Snow);
            Fill(x+14,63,438f*e.hp/e.max,8,Red);
            foreach(float r in new[]{.35f,.7f})Fill(x+14+438*r,61,2,12,Snow);
        }
        void ChapterHud(float mid,float bottom){
            foreach(var s in room.stations){
                if(!s.model.gameObject.activeSelf||s.type==Device.Beam)continue;
                Vector2 p=Pixel(s.Point+Vector3.up*1.94f);
                bool off=p.x<70||p.x>uiWidth-70||p.y<85||p.y>bottom-26;
                if(off && s!=near && s.type!=Device.Exit && s.type!=Device.Lift && s.type!=Device.Archive && s.type!=Device.Switch && s.type!=Device.Console && s.type!=Device.Core)continue;
                if(s.id==7&&s.type==Device.Exit&&!State.dash)continue;
                var from=new Vector2(mid,uiHeight*.5f);
                Vector2 offset=p-from;
                if(off)p=from+offset/Max(1,Max(Abs(offset.x)/(mid-84),Abs(offset.y)/(uiHeight*.5f-116)));
                bool can=s==near&&s.type!=Device.Barrier;
                string name=(can?"F   ":"")+Caption(s);
                Color c=Lock(s)!=null?new Color32(255,164,142,255):s.type==Device.Exit?Aqua:Amber;
                float w=Max(64,name.Length*16+20);
                Fill(p.x-w/2,p.y-13,w,26,Navy);
                Text(name,p.x-w/2,p.y-13,w,26,15,c);
                if(off)Text("▶",p.x-14+offset.normalized.x*(w/2+11),p.y-14+offset.normalized.y*23,28,28,20,Navy,Atan2(offset.y,offset.x)*Rad2Deg);
            }
            Panel(24,22,259,57,Aqua);
            Text("0"+(Area+1),31,20,65,57,25,Aqua);Fill(97,36,2,29,Snow);
            Text(Sector.Titles[Area],102,21,175,57,21,Snow);
            Panel(uiWidth-353,22,330,57,Amber);
            Text(Objective(),uiWidth-349,21,323,57,17,Snow);
            Panel(24,bottom,273,55,Aqua);
            Text("爱丽丝      "+hp+" / "+State.MaxHealth,28,bottom,267,44,20,Snow);
            Fill(33,bottom+44,256f*hp/State.MaxHealth,6,hp<30?Red:Aqua);
            if(CanPulse)Meter(uiWidth-335,bottom,138,"E","脉冲",pulse,pulseCooldown);
            else {Panel(uiWidth-335,bottom,138,53,CanCharge?Aqua:Amber);Text(CanCharge?"右键  贯穿":"基础炮",uiWidth-332,bottom,135,52,17,Snow);}
            if(State.dash)Meter(uiWidth-182,bottom,158,"空","冲刺",dash,DashLimit);
            else {Panel(uiWidth-182,bottom,158,53,Amber);Text("芯片   "+Loadout+" / 3",uiWidth-180,bottom,156,52,18,Snow);}
            if(help){
                Fill(mid-365,bottom+6,730,43,Navy);
                Text("WASD 移动    左键 射击    "+(State.dash?"空格 冲刺":CanCharge?"右键 蓄力":"滚轮 缩放")+"    F 互动    M 地图    Tab 芯片    Esc 暂停",mid-365,bottom+6,730,43,16,Snow);
            }
            if(notice>0||chapter.SaveError){
                Panel(mid-320,bottom-64,640,42,Amber);
                Text(chapter.SaveError?"无法写入进度，请检查存档目录":message,mid-317,bottom-64,634,42,17,Snow);
            }
            if(paused||finished){
                Fill(0,0,uiWidth,uiHeight,new Color(.03f,.09f,.17f,.65f));
                if(page==Page.Map)Atlas(mid);
                else if(page==Page.Chips)Inventory(mid);
                else{
                    float y=uiHeight*.5f-142;
                    Panel(mid-315,y,630,284,hp<=0?Red:Aqua);
                    Text(ending?"第一章   /   晴空之下的勇者":paused?"冒险暂停":"信号中断",mid-300,y+24,600,59,30,Snow);
                    Text(ending?"信号恢复了！下一站，中央数据塔。":"最近终端    "+Sector.Titles[State.checkpoint],mid-300,y+89,600,40,20,Aqua);
                    Text("芯片   "+State.Count(State.found)+" / 5       隐藏区域   "+State.Count(State.secrets)+" / 3",mid-300,y+135,600,39,19,Snow);
                    Text(ending?"Enter  继续探索     R  返回终端":paused?"Esc  继续     R  返回终端     H  显隐操作提示":"R  在终端复活",mid-305,y+184,610,44,19,Amber);
                    if(paused){
                        Text("长按 N 两秒清空本章进度并重新开始",mid-300,y+233,600,32,15,Snow);
                        Fill(mid-300,y+272,300*holdReset,4,Red);
                    }
                }
            }
            if(transition>0)Fill(0,0,uiWidth,uiHeight,new Color(.77f,.94f,1,transition*2.5f));
        }
        void Inventory(float mid){
            float y=uiHeight*.5f-245;
            Panel(mid-355,y,710,490,Aqua);
            Text("芯片管理       能量  "+Loadout+" / 3",mid-340,y+19,680,56,27,Snow);
            for(int i=0;i<5;i++){
                float row=y+90+i*65;
                bool owned=State.Has(i,State.found);
                Fill(mid-320,row,640,55,new Color(.14f,.31f,.48f,.93f));
                Text((i+1)+"    "+(owned?Expedition.Names[i]:"未发现"),mid-315,row,175,55,18,owned?Snow:Color.gray);
                Text(owned?Expedition.Effects[i]:"探索 "+Sector.Titles[new[]{2,3,4,5,1}[i]],mid-140,row,245,55,17,Snow);
                Text("消耗 "+Expedition.Costs[i],mid+100,row,93,55,16,Amber);
                Text(Chip(i)?"已装备":owned?(Loadout+Expedition.Costs[i]>3?"能量不足":"可装备"):"—",mid+190,row,128,55,17,Aqua);
            }
            Text("按 1–5 装备或卸下芯片        Tab 返回",mid-320,y+425,640,42,17,Amber);
        }
        void Atlas(float mid){
            float y=uiHeight*.5f;
            Panel(mid-600,y-266,1200,532,Aqua);
            Text("校园导览   /   第一章",mid-570,y-247,1140,48,26,Snow);
            Text("基础炮   "+(CanCharge?"  +  贯穿炮":"")+(CanPulse?"  +  电磁脉冲":"")+(State.dash?"  +  冲刺":""),mid+126,y+87,423,50,17,Aqua);
            float[] x={-490,-295,-100,-100,95,290,485,-295};
            float[] z={0,0,0,116,0,0,0,-116};
            Fill(mid-490,y-2,975,4,Aqua);Fill(mid-102,y,4,116,Aqua);
            Fill(mid-297,y-116,4,116,State.dash?Aqua:Color.gray);
            if(State.won){
                Fill(mid-490,y-166,975,3,Amber);
                Fill(mid-490,y-166,3,166,Amber);Fill(mid+485,y-166,3,166,Amber);
                Text("升降梯捷径",mid-80,y-198,160,32,16,Amber);
            }
            for(int i=0;i<8;i++){
                float a=mid+x[i],b=y+z[i];
                bool seen=State.Has(i,State.visited);
                Fill(a-82,b-35,164,70,i==Area?new Color(.04f,.72f,.85f):seen?new Color(.14f,.39f,.57f):new Color(.17f,.23f,.35f));
                Text(Sector.Titles[i],a-80,b-29,160,32,19,Snow);
                string line=i==Area?"当前位置":i==State.checkpoint?"存档点":!seen?"未探索":State.Clear(i)?"安全":"未清除";
                Text(line,a-80,b+2,160,29,15,i==Area?Navy:Aqua);
            }
            Text("隐藏区域  "+State.Count(State.secrets)+" / 3       芯片  "+State.Count(State.found)+" / 5       M 返回",mid-390,y+192,780,48,18,Amber);
        }
    }
}