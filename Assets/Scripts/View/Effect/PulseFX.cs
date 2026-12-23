using UnityEngine;
using System.Collections.Generic;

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
            public bool debris;
        }
        readonly List<Flash> pool=new List<Flash>();
        readonly Dictionary<int,AudioClip> sounds=new Dictionary<int,AudioClip>();
        MaterialPropertyBlock tint;
        AudioSource audioSource;

        internal RailFX rail;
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
        public void Sound(int key)=>audioSource.PlayOneShot(sounds[key],key==0?.23f:.4f);
        void OnDestroy(){DisposeEffects();rail?.Dispose();foreach(var clip in sounds.Values)Destroy(clip);}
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
            f.filter.sharedMesh=mesh;f.duration=duration;f.age=0;f.velocity=velocity;f.spin=0;f.debris=false;
            tint.SetColor("_Tint",color);f.renderer.SetPropertyBlock(tint);return f;
        }
        public void Tick(float dt){
            rail.Tick(dt);TickEffects(dt);
            foreach(var f in pool){
                if(!f.t.gameObject.activeSelf)continue;
                f.age+=dt;
                if(f.age>=f.duration)f.t.gameObject.SetActive(false);
                else{
                    if(f.debris)f.velocity.y-=19*dt;
                    if(f.spin!=0)f.t.Rotate(Vector3.right,f.spin*dt);
                    f.t.position+=f.velocity*dt;
                    if(f.debris&&f.t.position.y<.05f)f.t.gameObject.SetActive(false);
                    f.t.localScale=Vector3.Lerp(f.size,f.finish,f.age/f.duration);
                }
            }
        }
        public void Clear(){rail.Clear();TickEffects(10);foreach(var f in pool)f.t.gameObject.SetActive(false);}
        public void Ring(Vector3 p,float radius,Color c,float life=.32f){
            Spawn(hoop,p,Quaternion.identity,Vector3.one*.25f,Vector3.one*radius,c,life,Vector3.zero);
        }
        public void Shard(Vector3 start, Vector3 end, Color color){
            var delta=end-start;
            if(delta.sqrMagnitude<.001f)return;
            float duration=Mathf.Max(.04f,delta.magnitude/42);
            Ray(start,end,.035f,color,duration);
            Spawn(rod,start,Quaternion.LookRotation(delta),new Vector3(.13f,.13f,.42f),
                new Vector3(.08f,.08f,.28f),color,duration,delta/duration);
        }
        public void Dot(Vector3 p,float r,Color c,float life=.12f){
            Spawn(ball,p,Quaternion.identity,Vector3.one*r,Vector3.zero,c,life,Vector3.zero);
        }
        public void Ray(Vector3 a,Vector3 b,float width,Color color,float time){
            Vector3 delta=b-a;
            if(delta.sqrMagnitude<.0001f)return;
            Spawn(rod,(a+b)*.5f,Quaternion.LookRotation(delta),new Vector3(width,width,delta.magnitude),
                new Vector3(0,0,delta.magnitude),color,time,Vector3.zero);
        }
        public void Burst(Vector3 p,bool large,Color c){
            Dot(p,large?.7f:.25f,Color.white);
            if(large)Fragments(p);
            for(int i=0;i<(large?21:6);i++){
                var v=Random.onUnitSphere;
                Spawn(rod,p,Quaternion.LookRotation(v),new Vector3(.065f,.065f,large?.46f:.2f),Vector3.zero,
                    i%3==0?Color.white:c,Random.Range(.12f,.29f),v*Random.Range(2,large?7:4));
            }
        }
    }
}
