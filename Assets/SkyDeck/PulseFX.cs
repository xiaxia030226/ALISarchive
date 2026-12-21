using UnityEngine;
using System.Collections.Generic;

namespace SkyDeck
{
    // Shared pool for beams, ground rings and impact sparks.
    public sealed class PulseFX : MonoBehaviour
    {
        public Material lightMaterial;
        public Mesh hoop,ball,rod;
        public static readonly Color Cyan=new Color32(17,197,255,255), Coral=new Color32(255,68,78,255);
        class Flash {
            public Transform t;
            public MeshRenderer renderer;
            public MeshFilter filter;
            public Vector3 size,finish,velocity;
            public float age,duration;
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
            for(int k=0;k<5;k++){
                int n=new[]{4900,13500,8100,6000,16000}[k];
                float[] samples=new float[n];
                var noise=new System.Random(k);
                float phase=0;
                for(int i=0;i<n;i++){
                    float t=i/(float)n;
                    phase+=Mathf.PI*2/24000f*(k==4?550+220*Mathf.Floor(t*4):k==3?250+t*500:
                        (k==2?56:k==1?96:180)+(k==2?140:930)*Mathf.Exp(-9*t));
                    samples[i]=(.53f*Mathf.Sin(phase)+.17f*Mathf.Sin(phase*2)+
                        (float)(noise.NextDouble()-.5)*(k==4?0:k==2?.84f:.27f))*Mathf.Exp(-4*t)*Mathf.Min(i/60f,1);
                }
                var clip=AudioClip.Create("Pulse "+k,n,1,24000,false);clip.SetData(samples,0);sounds[k]=clip;
            }
        }
        public void Sound(int key)=>audioSource.PlayOneShot(sounds[key],key==0?.23f:.4f);
        void OnDestroy(){rail?.Dispose();foreach(var clip in sounds.Values)Destroy(clip);}
        void Spawn(Mesh mesh,Vector3 p,Quaternion rot,Vector3 size,Vector3 finish,Color color,float duration,Vector3 velocity)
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
            f.filter.sharedMesh=mesh;f.duration=duration;f.age=0;f.velocity=velocity;
            tint.SetColor("_Tint",color);f.renderer.SetPropertyBlock(tint);
        }
        public void Tick(float dt){
            rail.Tick(dt);
            foreach(var f in pool){
                if(!f.t.gameObject.activeSelf)continue;
                f.age+=dt;
                if(f.age>=f.duration)f.t.gameObject.SetActive(false);
                else{f.t.position+=f.velocity*dt;f.t.localScale=Vector3.Lerp(f.size,f.finish,f.age/f.duration);}
            }
        }
        public void Clear(){rail.Clear();foreach(var f in pool)f.t.gameObject.SetActive(false);}
        public void Ring(Vector3 p,float radius,Color c,float life=.32f){
            Spawn(hoop,p,Quaternion.identity,Vector3.one*.25f,Vector3.one*radius,c,life,Vector3.zero);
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
            for(int i=0;i<(large?21:6);i++){
                var v=Random.onUnitSphere;
                Spawn(rod,p,Quaternion.LookRotation(v),new Vector3(.065f,.065f,large?.46f:.2f),Vector3.zero,
                    i%3==0?Color.white:c,Random.Range(.12f,.29f),v*Random.Range(2,large?7:4));
            }
        }
    }
}