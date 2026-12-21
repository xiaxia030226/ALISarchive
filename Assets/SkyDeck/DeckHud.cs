using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace SkyDeck
{
    public sealed partial class DeckBattle
    {
        bool help=true;
        Font font;
        float uiWidth,uiHeight,scale;
        static readonly Color Navy=new Color32(17,43,77,238), Aqua=new Color32(91,239,255,255),
            Snow=Color.white, Amber=new Color32(255,211,84,255), Red=new Color32(244,67,92,255);
        Canvas canvas;
        readonly List<Graphic> elements=new List<Graphic>();
        int used;
        void InitHud(){
            font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","Microsoft JhengHei","SimHei","Arial"},30);
            canvas=new GameObject("Flight HUD",typeof(RectTransform)).AddComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=view;canvas.planeDistance=1;
        }
        T Take<T>(float x,float y,float w,float h,Color color,float angle=0) where T:Graphic
        {
            if(used>=elements.Count || !(elements[used] is T)){
                var obj=new GameObject(typeof(T).Name,typeof(RectTransform));
                obj.transform.SetParent(canvas.transform,false);obj.transform.SetSiblingIndex(used);
                var el=obj.AddComponent<T>();
                el.raycastTarget=false;
                el.rectTransform.anchorMin=el.rectTransform.anchorMax=new Vector2(0,1);
                elements.Insert(used,el);
            }
            var g=(T)elements[used++];
            g.gameObject.SetActive(true);
            g.rectTransform.anchoredPosition=new Vector2(x+w*.5f,-y-h*.5f);
            g.rectTransform.sizeDelta=new Vector2(w,h);
            g.rectTransform.localRotation=Quaternion.Euler(0,0,-angle);
            g.color=color;
            return g;
        }
        void Fill(float x,float y,float w,float h,Color color){
            if(w>0&&h>0)Take<Image>(x,y,w,h,color);
        }
        void Text(string s,float x,float y,float w,float h,int size,Color c,float angle=0){
            var t=Take<UnityEngine.UI.Text>(x,y,w,h,c,angle);
            t.font=font;t.fontSize=size;t.alignment=TextAnchor.MiddleCenter;
            t.fontStyle=FontStyle.Bold;t.horizontalOverflow=HorizontalWrapMode.Overflow;
            t.verticalOverflow=VerticalWrapMode.Overflow;t.text=s;
        }
        void Panel(float x,float y,float w,float h,Color edge){
            Fill(x+3,y+4,w,h,new Color(.12f,.23f,.41f,.18f));Fill(x,y,w,h,Navy);Fill(x,y,5,h,edge);
        }
        Vector2 Pixel(Vector3 p){
            var v=view.WorldToScreenPoint(p);
            return new Vector2(v.x/scale,uiHeight-v.y/scale);
        }
        void Meter(float x,float y,float w,string key,string name,float time,float duration){
            Panel(x,y,w,53,time>0?Color.gray:Aqua);
            Fill(x+12,y+10,31,29,Snow);Text(key,x+12,y+9,31,29,17,Navy);
            Text(time>0?time.ToString("0.0")+" s":name,x+43,y+2,w-43,42,17,Snow);
            Fill(x+8,y+47,(w-12)*(1-time/duration),3,Aqua);
        }
        void DrawHud(){
            used=0;
            scale=Mathf.Min(Screen.width/1440f,Screen.height/810f);
            canvas.scaleFactor=scale;
            uiWidth=Screen.width/scale;uiHeight=Screen.height/scale;
            float mid=uiWidth*.5f,bottom=uiHeight-79;
            if(chapter && loading){Fill(0,0,uiWidth,uiHeight,Navy);Text("千 年   /   区 域 连 接 中",0,uiHeight*.5f-30,uiWidth,60,24,Aqua);HideUnused();return;}
            if(hurt>0)Fill(0,0,uiWidth,uiHeight,new Color(1,.08f,.12f,hurt*.52f));
            foreach(var e in enemies){
                if(e.kind==4){BossBar(e);continue;}
                Vector2 p=Pixel(e.t.position+Vector3.up*(e.Heavy?.98f:.81f));
                if(p.x<32||p.x>uiWidth-32||p.y<35||p.y>uiHeight-35){
                    var edge=p-new Vector2(mid,uiHeight*.5f);
                    edge/=Mathf.Max(Mathf.Abs(edge.x)/(mid-22),Mathf.Abs(edge.y)/(uiHeight*.5f-24));
                    var a=new Vector2(mid,uiHeight*.5f)+edge;
                    Text("▶",a.x-15,a.y-15,30,30,23,Red,Mathf.Atan2(edge.y,edge.x)*Mathf.Rad2Deg);
                    continue;
                }
                float w=e.Heavy?76:57;
                Fill(p.x-w*.5f-2,p.y-2,w+4,9,Navy);Fill(p.x-w*.5f,p.y,w*e.hp/e.max,5,e.Flash>0?Snow:e.Heavy?Amber:Red);
                if(e.kind==2&&e.timer<.82f)Sight(e);
                if(e.kind!=3&&e.timer<.55f){
                    Fill(p.x-11,p.y-32,22,25,Red);Text("!",p.x-11,p.y-34,22,26,21,Snow);
                    var from=Pixel(e.t.position);var to=Pixel(e.t.position+e.aim*8);
                    for(int i=1;i<19;i++){
                        var q=Vector2.Lerp(from,to,i/18f);
                        Fill(q.x-2,q.y-2,5,5,Red);
                    }
                }
            }
            if(chapter)ChapterHud(mid,bottom);
            else{
            Panel(28,24,239,53,Aqua);Text("01",41,22,52,54,27,Aqua);
            Fill(103,37,2,26,new Color(.65f,.81f,1,.45f));
            Text("晴空训练场",109,23,147,53,21,Snow);
            Panel(uiWidth-310,24,201,53,Aqua);Text("WAVE   0"+wave+"  /  03",uiWidth-305,23,196,53,21,Snow);
            Panel(uiWidth-97,24,69,53,Amber);Text("× "+kills,uiWidth-94,23,65,53,19,Amber);
            Panel(28,bottom,295,53,Aqua);
            Text("爱丽丝",45,bottom,83,47,20,Snow);
            Text("HP  "+hp+" / 100",140,bottom,164,47,18,hp<=28?Red:Snow);
            Fill(36,bottom+44,281*hp/100f,6,hp<=28?Red:Aqua);
            Meter(uiWidth-337,bottom,142,"E","脉冲",pulse,pulseCooldown);
            Meter(uiWidth-182,bottom,154,"空","冲刺",dash,dashCooldown);
            if(help){
                Fill(mid-344,bottom+6,688,41,new Color(.055f,.14f,.27f,.82f));
                Text("WASD  移动     左键  射击     右键  蓄力     空格  冲刺     E  脉冲     H  隐藏",mid-344,bottom+5,688,41,16,Snow);
            }
            if(!started||rest>0||banner>0){
                float y=94;
                Panel(mid-155,y,310,42,Amber);
                Text(!started?"移动或开火，开始训练":rest>0?"区域安全    +20 HP":"第 "+wave+" 波   /   清除训练机",mid-153,y-1,306,42,18,Snow);
            }
            }
            if(!paused&&!finished){
                float x=Input.mousePosition.x/scale,y=uiHeight-Input.mousePosition.y/scale;
                Color c=hitMark>0?Red:charge>=.75f?Amber:Aqua;
                for(int i=0;i<4;i++){
                    float angle=i*90+(hitMark>0?45:0);
                    float cx=x+14*Mathf.Sin(angle*Mathf.Deg2Rad),cy=y-14*Mathf.Cos(angle*Mathf.Deg2Rad);
                    Take<Image>(cx-2.5f,cy-6,5,12,Navy,angle);
                    Take<Image>(cx-1.5f,cy-5,3,10,c,angle);
                }
                Fill(x-2,y-2,4,4,Navy);
                if(charge>0){Fill(x-41,y+26,82,9,Navy);Fill(x-39,y+28,78*charge,5,c);}
            }else if(!chapter){
                Fill(0,0,uiWidth,uiHeight,new Color(.04f,.12f,.22f,.43f));
                float y=uiHeight*.5f-106;
                Panel(mid-248,y,496,212,hp<=0?Red:Aqua);
                Text(paused?"训练暂停":hp>0?"训练完成":"训练中断",mid-240,y+18,480,63,38,Snow);
                Text("击破  "+kills+"     /     用时  "+elapsed.ToString("0.0")+" s",mid-240,y+79,480,43,21,Aqua);
                Text(paused?"ESC  继续       R  重新开始":"R  重新开始",mid-240,y+136,480,47,20,Amber);
            }
            HideUnused();
        }
        void HideUnused(){
            for(int i=used;i<elements.Count;i++)elements[i].gameObject.SetActive(false);
        }
    }
}