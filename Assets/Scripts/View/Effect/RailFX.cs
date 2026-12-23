using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    // 用飞行延迟和复用网格呈现弹道、剑光、命中及延迟回收。
    // One reusable transparent mesh for every active shell, trail and impact.
    // Damage stays on the input frame. The visual packet catches up within a few frames.
    sealed class RailFX
    {
        struct Event {
            public Vector3 start,end;
            public float energy,age,travel;
            public bool impact,perfect,sword;
            public GameObject wreck;
        }
        readonly List<Event> events=new List<Event>(16);
        readonly List<Vector3> vertices=new List<Vector3>(2048);
        readonly List<Color> colors=new List<Color>(2048);
        readonly List<Vector2> uv=new List<Vector2>(2048);
        readonly List<int> indices=new List<int>(3072);
        readonly Mesh mesh=new Mesh{name="Rail plasma"};
        readonly Material material;
        readonly MeshRenderer renderer;
        readonly PulseFX fx;
        Vector3 eye,right,up;
        static readonly Color Blue=new Color(.016f,.19f,1), Cyan=new Color(.04f,.87f,1.5f),
            Pink=new Color(1,.042f,.62f), Violet=new Color(.35f,.033f,1),
            Amber=new Color(1,.42f,.035f), White=new Color(1.65f,1.65f,1.65f);

        public RailFX(PulseFX owner){
            fx=owner;
            material=new Material(Resources.Load<Shader>("RailLight"));
            var obj=new GameObject("Rail plasma");
            obj.transform.SetParent(owner.transform,false);
            mesh.MarkDynamic();
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=obj.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.sharedMaterial=material;
            renderer.enabled=false;
        }
        public void Dispose(){
            Object.Destroy(mesh);
            Object.Destroy(material);
        }
        public void Clear(){
            foreach(var e in events)if(e.wreck)Object.Destroy(e.wreck);
            events.Clear();
            renderer.enabled=false;
        }

        // 飞行延迟只控制表现，命中和击杀已在输入帧完成。
        public static float Flight(float distance)=>Max(0,distance)/100f;
        public void Impact(Vector3 point,float distance,float energy,GameObject wreck=null){
            events.Add(new Event{impact=true,wreck=wreck,start=point,age=-Flight(distance),energy=energy});
        }
        public void Launch(Vector3 a,Vector3 b,float energy,Transform camera,bool perfect=false,bool sword=false){
            right=camera.right;up=camera.up;eye=-camera.forward;
            events.Add(new Event{start=a,end=b,perfect=perfect,sword=sword,travel=Flight((b-a).magnitude),energy=energy});
            Tick(0);
        }
        public void Tick(float dt){
            if(events.Count==0)return;
            vertices.Clear();colors.Clear();uv.Clear();indices.Clear();
            for(int i=events.Count-1;i>=0;i--){
                var e=events[i];
                e.age+=dt;
                if(e.age>e.travel+.26f){events.RemoveAt(i);continue;}
                if(e.wreck&&e.age>=0){
                    Object.Destroy(e.wreck);
                    e.wreck=null;
                    fx.Burst(e.start,true,new Color(1,.65f,.09f));
                    fx.Sound(2);
                }
                events[i]=e;
                if(e.age<0)continue;
                if(e.impact)Detonate(e.start,e.age,e.energy);
                else if(e.sword)LightSword(e);
                else Shell(e);
            }
            renderer.enabled=vertices.Count>0;
            if(!renderer.enabled)return;
            mesh.Clear(false);
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
        }

        void Quad(Vector3 a,Vector3 b,Vector3 wa,Vector3 wb,Color color,float opacity,float round){
            int n=vertices.Count;
            vertices.Add(a-wa);vertices.Add(a+wa);vertices.Add(b+wb);vertices.Add(b-wb);
            uv.Add(new Vector2(-round,-1));uv.Add(new Vector2(-round,1));
            uv.Add(new Vector2(round,1));uv.Add(new Vector2(round,-1));
            color.a=Clamp01(opacity);
            for(int i=0;i<4;i++)colors.Add(color);
            indices.Add(n);indices.Add(n+1);indices.Add(n+2);
            indices.Add(n);indices.Add(n+2);indices.Add(n+3);
        }
        void Glow(Vector3 p,float radius,Color color,float alpha){
            Quad(p-right*radius,p+right*radius,up*radius,up*radius,color,alpha,1);
        }
        void Streak(Vector3 a,Vector3 b,float w0,float w1,Color color,float alpha){
            Vector3 side=Vector3.Cross(b-a,eye).normalized;
            Quad(a,b,side*w0,side*w1,color,alpha,0);
        }
        void Hoop(Vector3 p,Vector3 u,Vector3 v,float radius,float width,Color c,float alpha){
            Vector3 d=u;
            for(int i=1;i<=32;i++){
                float angle=i*(PI/16);
                Vector3 next=Cos(angle)*u+Sin(angle)*v;
                Quad(p+d*radius,p+next*radius,d*width,next*width,c,alpha,0);
                d=next;
            }
        }
        Vector3 Spoke(float angle)=>right*Cos(angle)+up*Sin(angle);
        void Shell(Event e){
            float scale=1+e.energy*1.24f;
            float t=e.age;
            var delta=e.end-e.start;
            var forward=delta.normalized;
            var side=Vector3.Cross(forward,eye).normalized;
            var across=Vector3.Cross(side,forward);
            float flash=Clamp01(1-t/.122f);
            if(flash>0){
                var p=e.start+eye*.09f;
                float r=scale*(1-.44f*flash);
                Glow(p,.99f*r,Amber,flash);
                Glow(p,.62f*r,White,flash*1.8f);
                for(int i=0;i<6;i++){
                    var d=Spoke(i*PI/3+.35f);
                    Streak(p,p+r*d*(i%2==0?.79f:.48f),r*.092f,0,White,flash);
                }
                Hoop(p+forward*(1-flash)*r,side,across,.62f*r,.045f*r,Amber,flash);
            }
            float fade=1-Clamp01((t-e.travel)/(.079f+.05f*e.energy));
            if(fade<=0)return;
            float reach=Clamp01((t+.003f)/Max(.001f,e.travel));
            var head=e.start+delta*reach;
            float length=Min((head-e.start).magnitude,(3.75f+e.energy*4.8f)*fade);
            var tail=head-forward*length;
            float w=.187f*scale*fade;
            Streak(tail,head,0,w*2.6f,Blue,.48f*fade);
            Streak(tail,head,0,w*1.53f,Cyan,fade);
            Streak(tail,head,0,w*.78f,White,fade);
            for(int i=0;i<4;i++){
                float a=i*1.571f+t*41;
                var radial=side*Cos(a)+across*Sin(a);
                var p=head+radial*w;
                Streak(p-forward*length*(.44f+.13f*i)+radial*w*.69f,p,0,w*.21f,
                    i%2==0?Violet:Cyan,fade);
            }
            Glow(head,.39f*scale,Blue,fade);
            Glow(head,.268f*scale,Cyan,fade);
            Glow(head,.198f*scale,White,fade);
            if(e.perfect){
                for(int i=-1;i<=1;i+=2){
                    Vector3 edge=side*(i*w*1.7f);
                    Streak(tail+edge,head+edge*.34f,0,.105f,Amber,fade);
                    Hoop(head-forward*length*(.36f+.09f*i),side,across,w*2,.066f,Amber,fade);
                }
            }
            if(e.energy>=.75f){
                Hoop(head-forward*length*.13f,side,across,w*1.43f,.046f,Cyan,fade);
                Hoop(head-forward*length*.26f,side,across,w*1.73f,.028f,Violet,fade);
            }
        }
        void LightSword(Event e){
            float a=Clamp01(1-Max(0,e.age-e.travel)/.26f);
            float width=a*(1.32f+.085f*Sin(e.age*91));
            Vector3 beam=e.end-e.start,dir=beam.normalized;
            Vector3 side=Vector3.Cross(dir,eye).normalized,across=Vector3.Cross(side,dir);
            var tip=e.start+beam*Clamp01((e.age+.012f)/Max(.001f,e.travel));
            Streak(e.start,tip,2*width,2.45f*width,Blue,a);
            Streak(e.start,tip,1.24f*width,1.66f*width,Cyan,a);
            Streak(e.start,tip,width*.82f,width,White,a);
            for(int i=0;i<6;i++){
                float angle=i*PI/3+e.age*20;
                var d=(side*Cos(angle)+across*Sin(angle))*width;
                Streak(e.start+d*.58f,tip+d*1.21f,.032f,.091f,i%2==0?White:Cyan,a);
                float t=Repeat(i/6f+e.age*1.82f,1);
                Hoop(Vector3.Lerp(e.start,tip,t),side,across,width*(.88f+t*.6f),.059f,Cyan,a);
            }
            Glow(tip,width*1.94f,White,a);
            Glow(e.start,width*1.43f,Cyan,a);
            Glow(e.start,width*.85f,White,a);
        }

        void Detonate(Vector3 point,float t,float energy){
            // Bias towards the camera so the burst is visible over the target shell.
            var p=point+eye*1.34f;
            float f=Clamp01(t/.238f),alpha=1-f;
            float r=(.37f+.65f*(1-alpha*alpha))*(1+energy*.59f);
            Glow(p,r*1.39f,Violet,alpha*.77f);
            Glow(p,r,Pink,alpha);
            Hoop(p,right,up,r*.84f,.07f*alpha,Pink,alpha);
            for(int i=0;i<11;i++){
                Vector3 d=Spoke(i*2.4f+.28f);
                float l=r*(1.06f+.196f*(i%4));
                var tip=p+d*l;
                Streak(p+d*l*f,tip,r*.18f*alpha,0,i%3==0?Cyan:Pink,alpha);
                Streak(p+d*l*f,tip,r*.094f*alpha,0,White,alpha);
                Glow(tip,.076f*alpha,White,alpha);
            }
            Glow(p,r*.824f,White,alpha*1.7f);
        }
    }
}
