using UnityEngine;
using System.Collections.Generic;
using static SkyDeck.PrismFX.Glyph;

namespace SkyDeck
{
    // 提供重复可用的特效对象、几何形状和运行时生成的声音。
    // Shared pool for beams, ground rings and impact sparks.
    public sealed partial class PulseFX : MonoBehaviour
    {
        public Material lightMaterial;
        public Mesh hoop,ball,rod;
        public static readonly Color Cyan=new Color32(17,197,255,255), Coral=new Color32(255,68,78,255);
        class Flash {
            public Transform t;
            public MeshRenderer renderer;
            public MeshFilter filter;
            public Vector3 size,finish,velocity;
            public float age,duration,spin;
        }
        readonly List<Flash> pool=new List<Flash>();
        readonly Dictionary<int,AudioClip> sounds=new Dictionary<int,AudioClip>();
        MaterialPropertyBlock tint;
        AudioSource audioSource;

        internal RailFX rail;
        internal PrismFX prism;
        void Awake(){
            rail=new RailFX(this);
            tint=new MaterialPropertyBlock();
            audioSource=gameObject.AddComponent<AudioSource>();
            int[] lengths={4900,13500,8100,6000,16000,6500,14700,16400,22500};
            for(int k=0;k<lengths.Length;k++){
                int n=lengths[k];
                float[] samples=new float[n];
                var noise=new System.Random(k);
                float phase=0;
                for(int i=0;i<n;i++){
                    float t=i/(float)n;
                    phase+=Mathf.PI*2/24000f*(k==8?57+620*Mathf.Exp(-12*t):k==7?140+790*t*t:
                        k==6?124+1240*Mathf.Exp(-7*t):k==5?t<.34f?1175:1760:k==4?550+220*Mathf.Floor(t*4):k==3?250+t*500:
                        (k==2?56:k==1?96:180)+(k==2?140:930)*Mathf.Exp(-9*t));
                    samples[i]=(.53f*Mathf.Sin(phase)+.17f*Mathf.Sin(phase*2)+
                        (float)(noise.NextDouble()-.5)*(k==4||k==5||k==7?0:k==2||k==8?.84f:.27f))*
                        (k==7?Mathf.Sin(t*3.14159f):Mathf.Exp(-4*t))*Mathf.Min(i/60f,1);
                }
                var clip=AudioClip.Create("Pulse "+k,n,1,24000,false);clip.SetData(samples,0);sounds[k]=clip;
            }
        }
        internal void Step()=>audioSource.PlayOneShot(sounds[2],.044f);
        public void Sound(int key)=>audioSource.PlayOneShot(sounds[key],key==0?.23f:.4f);
        void OnDestroy(){DisposeEffects();prism?.Dispose();rail?.Dispose();foreach(var clip in sounds.Values)Destroy(clip);}
        Flash Spawn(Mesh mesh,Vector3 p,Quaternion rot,Vector3 size,Vector3 finish,Color color,float duration,Vector3 velocity)
        {
            Flash f=null;
            for(int i=0;i<pool.Count;i++) if(!pool[i].t.gameObject.activeSelf){f=pool[i];break;}
            if(f==null){
                var obj=new GameObject("Flash");obj.transform.SetParent(transform,false);
                f=new Flash{t=obj.transform,renderer=obj.AddComponent<MeshRenderer>(),filter=obj.AddComponent<MeshFilter>()};
                f.renderer.sharedMaterial=lightMaterial;
                f.renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;pool.Add(f);
            }
            f.t.gameObject.SetActive(true);
            f.t.SetPositionAndRotation(p,rot);f.t.localScale=f.size=size;f.finish=finish;
            f.filter.sharedMesh=mesh;f.duration=duration;f.age=0;f.velocity=velocity;f.spin=0;
            tint.SetColor("_Tint",color);f.renderer.SetPropertyBlock(tint);return f;
        }
        public void Tick(float dt){
            prism.Tick(dt);rail.Tick(dt);TickEffects(dt);
            foreach(var f in pool){
                if(!f.t.gameObject.activeSelf)continue;
                f.age+=dt;
                if(f.age>=f.duration)f.t.gameObject.SetActive(false);
                else{
                    if(f.spin!=0)f.t.Rotate(Vector3.right,f.spin*dt);
                    f.t.position+=f.velocity*dt;
                    f.t.localScale=Vector3.Lerp(f.size,f.finish,f.age/f.duration);
                }
            }
        }
        public void Clear(){prism.Clear();rail.Clear();TickEffects(10);foreach(var f in pool)f.t.gameObject.SetActive(false);}
        public void Ring(Vector3 p,float radius,Color c,float life=.32f) =>
            prism.Emit(Wave,p,radius,c,life);

        public void Warning(Vector3 p,float radius,float life) =>
            prism.Emit(Danger,p,radius,Coral,life);

        public void Shard(Vector3 start, Vector3 end, Color color){
            var delta=end-start;
            if(delta.sqrMagnitude<.001f)return;
            float duration=Mathf.Max(.04f,delta.magnitude/42);
            Ray(start,end,.061f,color,duration);
            prism.Emit(Star,start,.32f,color,duration,delta);
        }

        public void Dot(Vector3 p,float r,Color c,float life=.12f) =>
            prism.Emit(Star,p,r*1.32f,c,life);

        public void Ray(Vector3 a,Vector3 b,float width,Color color,float time){
            Vector3 delta=b-a;
            if(delta.sqrMagnitude<.0001f)return;
            prism.Emit(Beam,a,width,color,time,delta);
        }

        public void Burst(Vector3 p,bool large,Color c){
            prism.Emit(Star,p,large ? 1.34f : .54f,c,large ? .238f : .15f);
            int count=large ? 15 : 5;
            for(int i=0;i<count;i++){
                float a=i*2.4f;
                var v=new Vector3(Mathf.Cos(a),.21f+(i%4)*.31f,Mathf.Sin(a));
                float reach=(large ? 1.25f : .51f)*(.68f+.17f*(i%5));
                Color tint=i%5==0 ? Color.white : i%3==0 && large ? Cyan : c;
                prism.Emit(i%4==0 ? Star : Chip,p,large ? .195f : .117f,tint,
                    (large ? .39f : .21f)+.026f*(i%4),v*reach);
            }
        }

        public void Pickup(Vector3 p){
            Ring(p,.93f,Cyan,.28f);
            for(int i=0;i<8;i++){
                float a=i*Mathf.PI*.25f;
                var offset=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*.43f;
                prism.Emit(i%2==0 ? Star : Chip,p+offset,.18f,Cyan,.4f,
                    Vector3.up*(1.06f+i%3*.26f)-offset);
            }
        }
    }
}
