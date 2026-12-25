using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    // One dynamic batch for world-space indicators and camera-facing glints.
    // The shader receives combat age instead of _Time, including during slow motion.
    internal sealed class PrismFX
    {
        internal enum Glyph { Wave, Danger, Sigil, Repair, Star, Chip, Beam, Focus, Bolt, Shield }
        struct Stamp
        {
            public Glyph glyph;
            public Vector3 p, vector;
            public Color tint;
            public Enemy warningSource;
            public SkillFields.Field repair;
            public float radius, age, life;
        }
        readonly List<Stamp> stamps = new List<Stamp>(96);
        readonly List<Vector3> vertices = new List<Vector3>(512);
        readonly List<Vector4> uv = new List<Vector4>(512);
        readonly List<Color> colors = new List<Color>(512);
        readonly List<int> indices = new List<int>(768);
        readonly Mesh batch = new Mesh { name="Prism effects" };
        readonly Material paint = new Material(Resources.Load<Shader>("ALISGame/Prism"));
        readonly MeshRenderer renderer;
        readonly Transform camera, orb;
        readonly BattleArena arena;

        public PrismFX(Transform parent, Transform camera, Transform orb, BattleArena arena)
        {
            this.camera=camera;
            this.orb=orb;
            this.arena=arena;
            orb.GetComponent<MeshRenderer>().enabled=false;
            var go=new GameObject("Prism effects");
            go.transform.SetParent(parent,false);
            batch.MarkDynamic();
            batch.indexFormat=IndexFormat.UInt32;
            go.AddComponent<MeshFilter>().sharedMesh=batch;
            renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=paint;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.enabled=false;
        }
        public void Dispose()
        {
            if(Application.isPlaying)
            {
                Object.Destroy(batch);
                Object.Destroy(paint);
            }
            else
            {
                Object.DestroyImmediate(batch);
                Object.DestroyImmediate(paint);
            }
        }
        public void Clear()
        {
            stamps.Clear();
            renderer.enabled=false;
        }
        public void Emit(Glyph glyph,Vector3 point,float radius,Color tint,float life,Vector3 vector=default)
        {
            if(radius<=0 || life<=0) return;
            if(glyph<=Glyph.Repair || glyph==Glyph.Shield) point.y=Max(.069f,point.y);
            stamps.Add(new Stamp{glyph=glyph,p=point,radius=radius,tint=tint.linear,life=life,vector=vector});
        }
        public void Warning(Enemy source, Vector3 point, float radius, float life)
        {
            point.y=.08f;
            stamps.Add(new Stamp { glyph=Glyph.Danger, p=point, radius=radius, tint=PulseFX.Coral.linear,
                life=life, warningSource=source });
        }
        public void Repair(SkillFields.Field field)
        {
            stamps.Add(new Stamp { glyph=Glyph.Repair, p=field.point+Vector3.up*.08f, radius=field.radius,
                tint=((Color)new Color32(30,211,157,255)).linear, life=field.remaining, repair=field });
        }
        bool Active(Stamp stamp)
        {
            if(stamp.warningSource!=null)
                return stamp.warningSource.wind>0 && arena.enemies.Contains(stamp.warningSource);
            if(stamp.repair!=null) return stamp.repair.remaining>0;
            return stamp.age<stamp.life;
        }
        public void Tick(float dt)
        {
            int write=0;
            for(int i=0;i<stamps.Count;i++)
            {
                var s=stamps[i];
                s.age+=dt;
                if(Active(s)) stamps[write++]=s;
            }
            stamps.RemoveRange(write,stamps.Count-write);
        }
        void Quad(Vector3 p,Vector3 dx,Vector3 dy,Glyph glyph,float t,Color tint)
        {
            int n=vertices.Count;
            vertices.Add(p-dx-dy); vertices.Add(p-dx+dy); vertices.Add(p+dx+dy); vertices.Add(p+dx-dy);
            uv.Add(new Vector4(-1,-1,(int)glyph,t)); uv.Add(new Vector4(-1,1,(int)glyph,t));
            uv.Add(new Vector4(1,1,(int)glyph,t)); uv.Add(new Vector4(1,-1,(int)glyph,t));
            for(int j=0;j<4;j++) colors.Add(tint);
            indices.Add(n);indices.Add(n+1);indices.Add(n+2);indices.Add(n);indices.Add(n+2);indices.Add(n+3);
        }
        public void Draw()
        {
            if(stamps.Count==0 && !orb.gameObject.activeSelf && arena.rounds.Count==0)
            {
                renderer.enabled=false;
                return;
            }
            vertices.Clear(); colors.Clear(); uv.Clear(); indices.Clear();
            Vector3 right=camera.right,up=camera.up,forward=camera.forward;
            foreach(var s in stamps)
            {
                // Damage and healing resolve after Tick and before LateUpdate.
                if(!Active(s)) continue;
                float t=s.age/Max(.0001f,s.life),r=s.radius;
                if(s.warningSource!=null)
                    t=Clamp01(1-s.warningSource.timer/s.life);
                if(s.repair!=null) t=s.age*.94f;
                if(s.glyph<=Glyph.Repair || s.glyph==Glyph.Shield)
                {
                    if(s.glyph==Glyph.Wave) r*=1-.92f*(1-t)*(1-t);
                    if(s.glyph==Glyph.Sigil) r*=SmoothStep(.18f,1,t*4);
                    r*=1.08f;
                    Quad(s.p,Vector3.right*r,Vector3.forward*r,s.glyph,t,s.tint);
                }
                else if(s.glyph==Glyph.Beam)
                {
                    var side=Vector3.Cross(forward,s.vector).normalized;
                    Quad(s.p+s.vector*.5f,s.vector*.5f,side*(r*1.48f),s.glyph,t,s.tint);
                }
                else
                {
                    float ease=t*(2-t);
                    Vector3 p=s.p+s.vector*ease;
                    r*=1-.62f*t;
                    Quad(p,right*r,up*r,s.glyph,t,s.tint);
                }
            }
            if(orb.gameObject.activeSelf)
            {
                float r=orb.localScale.x*2.03f+.15f;
                Quad(orb.position,right*r,up*r,Glyph.Focus,arena.clock,PulseFX.Cyan.linear);
            }
            foreach(var bolt in arena.rounds)
            {
                var d=Vector3.ProjectOnPlane(bolt.Velocity,forward).normalized;
                if(d.sqrMagnitude<.01f) d=right;
                var side=Vector3.Cross(forward,d);
                Quad(bolt.Position-d*.196f-forward*.18f,d*.52f,side*.232f,Glyph.Bolt,0,PulseFX.Coral.linear);
            }
            batch.Clear();
            batch.SetVertices(vertices);batch.SetColors(colors);batch.SetUVs(0,uv);batch.SetTriangles(indices,0);
            renderer.enabled=vertices.Count>0;
        }
    }
}
