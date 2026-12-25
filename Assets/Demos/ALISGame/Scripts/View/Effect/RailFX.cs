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
            Ice=new Color(.45f,.96f,1), Violet=new Color(.21f,.16f,1),
            Amber=new Color(1,.64f,.053f), White=new Color(1,1,1);

        public RailFX(PulseFX owner){
            fx=owner;
            material=new Material(Resources.Load<Shader>("ALISGame/RailLight"));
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
            uv.Add(new Vector2(round==2 ? 2 : -round,-1));uv.Add(new Vector2(round==2 ? 2 : -round,1));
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
        // Hard cut enamel planes over soft falloff, all in the same draw call.
        void Edge(Vector3 a,Vector3 b,float w0,float w1,Color color,float alpha){
            var side=Vector3.Cross(b-a,eye).normalized;
            Quad(a,b,side*w0,side*w1,color,alpha,2);
        }
        void Star(Vector3 p,float r,float angle,Color tint,float alpha){
            for(int k=0;k<4;k++){
                var d=Spoke(angle+k*PI*.5f);
                float length=r*(k%2==0 ? .68f : 1);
                Edge(p,p+d*length,r*.105f,0,tint,alpha);
                Edge(p,p+d*length*.82f,r*.064f,0,White,alpha);
            }
        }
        void Diamond(Vector3 p,Vector3 a,Vector3 b,float r,float width,Color color,float alpha){
            for(int k=0;k<4;k++){
                var v=p+a*r;
                var w=p+b*r;
                Edge(v,w,width,width,color,alpha);
                var temp=a;
                a=b;b=-temp;
            }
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
                var tint=e.perfect ? Amber : Cyan;
                Glow(p,.83f*r,Blue,flash*.72f);
                Glow(p,.52f*r,White,flash);
                Star(p,.74f*r,.19f,tint,flash);
                Diamond(p+forward*(1-flash)*r,side,across,.49f*r,.018f*r,tint,flash);
                Hoop(p+forward*(1-flash)*r,side,across,.62f*r,.027f*r,tint,flash);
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
            Edge(tail,head,0,w*.54f,Ice,fade);
            Edge(tail,head,0,w*.31f,White,fade);
            for(int k=-1;k<=1;k+=2){
                var offset=side*(k*w);
                Edge(tail+offset*.24f,head+offset,.006f,w*.12f,Blue,fade*.9f);
                Edge(head-forward*length*.53f+offset*1.53f,head+offset*1.39f,0,w*.057f,Cyan,fade);
            }
            for(int i=0;i<4;i++){
                float a=i*1.571f+t*41;
                var radial=side*Cos(a)+across*Sin(a);
                var p=head+radial*w;
                Streak(p-forward*length*(.44f+.13f*i)+radial*w*.69f,p,0,w*.21f,
                    i%2==0?Violet:Cyan,fade);
            }
            Glow(head,.29f*scale,Blue,fade);
            Glow(head,.268f*scale,Cyan,fade);
            Star(head,.32f*scale,.24f,Cyan,fade);
            if(e.perfect){
                for(int i=-1;i<=1;i+=2){
                    Vector3 edge=side*(i*w*1.7f);
                    Edge(tail+edge,head+edge*.34f,0,.043f,Amber,fade);
                    Diamond(head-forward*length*(.4f+.17f*i),side,across,w*2,.027f,Amber,fade);
                }
            }
            if(e.energy>=.75f){
                Hoop(head-forward*length*.13f,side,across,w*1.43f,.046f,Cyan,fade);
                Hoop(head-forward*length*.26f,side,across,w*1.73f,.028f,Violet,fade);
            }
        }
        void LightSword(Event e){
            float a=1-Clamp01((e.age-e.travel)/.26f);
            Vector3 beam=e.end-e.start,dir=beam.normalized;
            if(beam.sqrMagnitude<.0001f) return;
            Vector3 side=Vector3.Cross(dir,eye).normalized,across=Vector3.Cross(side,dir);
            float reach=Clamp01((e.age+.012f)/Max(.001f,e.travel));
            var tip=e.start+beam*reach;
            var axis=tip-e.start;
            float width=a*(1+.04f*Sin(e.age*83));
            var basePoint=e.start+axis*.12f;
            var shoulder=e.start+axis*.82f;
            // Taper both ends so the shooter and the impact silhouette remain readable.
            Streak(e.start,tip,.73f*width,1.93f*width,Blue,a*.66f);
            Streak(e.start,tip,.45f*width,1.36f*width,Cyan,a*.84f);
            for(int k=-1;k<=1;k+=2){
                var n=side*(k*width);
                Edge(e.start,shoulder+n*.59f,.016f,.156f*width,Blue,a);
                Edge(shoulder+n*.59f,tip,.156f*width,0,Blue,a);
                Edge(basePoint+n*.19f,shoulder+n*.51f,.029f*width,.077f*width,Cyan,a);
                Edge(shoulder+n*.51f,tip,.077f*width,0,Cyan,a);
                for(int i=0;i<4;i++){
                    float u=Repeat(.24f*i+e.age*1.32f+(k>0?.11f:0),1);
                    var q=e.start+axis*u+n*(.91f+.21f*Sin(u*14));
                    Edge(q-axis*Min(.16f,u),q,0,.038f*width,i%2==0?White:Cyan,a);
                    if(i%2==0) Star(q,.175f*width,.21f,Cyan,a);
                }
            }
            Edge(e.start,shoulder,.068f*width,.385f*width,Ice,a);
            Edge(shoulder,tip,.385f*width,0,Ice,a);
            Edge(e.start,shoulder,.042f*width,.206f*width,White,a);
            Edge(shoulder,tip,.206f*width,0,White,a);
            for(int i=0;i<3;i++){
                float u=Repeat(i/3f+e.age*1.57f,1);
                float w=width*(.86f+.68f*u);
                var p=e.start+axis*u;
                Diamond(p,side,across,w,.037f*width,Blue,a);
                Diamond(p,side,across,w*.937f,.019f*width,White,a);
                Hoop(p,side,across,w*.68f,.037f*width,Cyan,a);
                for(int k=-1;k<=1;k+=2) Star(p+side*(w*k),.247f*width,.12f,Ice,a);
            }
            Glow(tip,width*1.16f,Cyan,a);
            Star(tip,1.33f*width,.16f,Blue,a);
            Glow(e.start,width*.97f,Blue,a);
            Star(e.start,width*.89f,.29f,Cyan,a);
        }

        void Detonate(Vector3 point,float t,float energy){
            var p=point+eye*1.34f;
            float f=Clamp01(t/.238f),alpha=1-f;
            float r=(.32f+.63f*(1-alpha*alpha))*(1+energy*.51f);
            Glow(p,r*1.16f,Blue,alpha*.71f);
            Glow(p,r*.73f,Cyan,alpha);
            Hoop(p,right,up,r*.78f,.049f,Cyan,alpha);
            Diamond(p,right,up,r*.92f,.015f,Ice,alpha);
            for(int i=0;i<9;i++){
                Vector3 d=Spoke(i*2.4f+.28f);
                float l=r*(.79f+.181f*(i%4));
                var tip=p+d*l;
                Edge(p+d*l*f,tip,r*.084f*alpha,0,i%3==0?Amber:Blue,alpha);
                Edge(p+d*l*f,tip,r*.043f*alpha,0,White,alpha);
                if(i%2==0) Star(tip,.123f*r,.1f,White,alpha);
            }
            Star(p,r*.92f,.21f,White,alpha);
        }
    }
}
