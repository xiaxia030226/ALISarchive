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
            // Reuse graphics even when floating labels change the draw order.
            if(used<elements.Count && !(elements[used] is T)){
                for(int i=used+1;i<elements.Count;i++)if(elements[i] is T){
                    var found=elements[i];
                    elements.RemoveAt(i);elements.Insert(used,found);
                    found.transform.SetSiblingIndex(used);break;
                }
            }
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
        void DrawHud(){
            used=0;
            scale=Mathf.Min(view.pixelWidth/1440f,view.pixelHeight/810f);
            canvas.scaleFactor=scale;
            uiWidth=view.pixelWidth/scale;uiHeight=view.pixelHeight/scale;
            float mid=uiWidth*.5f,bottom=uiHeight-79;
            if(chapter && loading){Fill(0,0,uiWidth,uiHeight,Navy);Text("千 年   /   区 域 连 接 中",0,uiHeight*.5f-30,uiWidth,60,24,Aqua);HideUnused();return;}
            CombatHud(bottom,mid);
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
                Fill(p.x-w*.5f-2,p.y-2,w+4,9,Navy);HealthBar(p.x-w*.5f,p.y,w,5,e.hp,e.loss,e.max,e.Flash>0?Snow:e.Heavy?Amber:Red);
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
            if(!started||rest>0||banner>0){
                float y=94;
                Panel(mid-155,y,310,42,Amber);
                Text(!started?"移动或开火，开始训练":rest>0?wave==Waves?"全部击破！":"区域安全    +20 HP":"第 "+wave+" 波   /   清除训练机",mid-153,y-1,306,42,18,Snow);
            }
            }
            if(!paused&&!finished){
                var aim=Casting?Pixel(lockedTarget):new Vector2(Input.mousePosition.x/scale,uiHeight-Input.mousePosition.y/scale);
                float x=aim.x,y=aim.y;
                Color c=Perfect?Snow:hitMark>0?Red:charge>=.75f?Amber:Aqua;
                if(Perfect){
                    float r=22+fullAge*94;
                    for(int i=0;i<4;i++){
                        float a=i*Mathf.PI*.5f;
                        Take<Image>(x-3+r*Mathf.Cos(a),y-3+r*Mathf.Sin(a),6,6,Amber,45);
                    }
                    Fill(x-38,y+39,76,24,Navy);Text("完美",x-38,y+39,76,24,16,Amber);
                }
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