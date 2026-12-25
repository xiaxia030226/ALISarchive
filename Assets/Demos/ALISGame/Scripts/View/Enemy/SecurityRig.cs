using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    // 驱动安保机机械动作，用速度积分避免阶段切换时旋转突变。
    // All motion uses the battle clock so pausing and transitions freeze the rig.
    public sealed class SecurityRig : MonoBehaviour
    {
        static readonly int Lock=Shader.PropertyToID("_Lock"), Flash=Shader.PropertyToID("_Flash");
        Renderer[] surfaces;
        MaterialPropertyBlock tint;
        Transform lens,crown,barrel,left,right,wingL,wingR,tailL,tailR;
        Transform[] feet;
        Vector3 podHome,railHome,crownHome;
        float fired=-1,spread;

        internal void RefreshSurfaces() => surfaces=GetComponentsInChildren<Renderer>();

        void Awake(){
            RefreshSurfaces();
            tint=new MaterialPropertyBlock();
            lens=transform.Find("Lens");
            crown=transform.Find("Crown");
            barrel=transform.Find("Barrel");
            left=transform.Find("PodL");
            right=transform.Find("PodR");
            wingL=transform.Find("WingL");
            wingR=transform.Find("WingR");
            tailL=transform.Find("TailL");
            tailR=transform.Find("TailR");
            if(left)podHome=left.localPosition;
            if(barrel)railHome=barrel.localPosition;
            if(crown)crownHome=crown.localPosition;
            if(crown&&!tailL){
                feet=new Transform[4];
                for(int i=0;i<4;i++)feet[i]=transform.Find("Foot"+i);
            }
        }

        public void Fire(float clock)=>fired=clock;

        public void Animate(float clock,float phase,float timer,float hit,float wind=0,
                            int stage=1,bool rush=false,bool sweep=false,float dt=0){
            float wave=Sin(clock*3+phase);
            float lockOn=Clamp01(1-timer/(barrel||tailL?.82f:.55f));
            float kick=Pow(1-Clamp01((clock-fired)/.23f),2);
            bool open=tailL&&wind>0;
            if(tailL){
                spread=MoveTowards(spread,open?1.2f:rush?-.5f:(stage-1)*.42f,dt*3);
                lockOn=open?.18f:rush||sweep?1:lockOn;
            }
            lens.localRotation=Quaternion.Euler(-6,15*wave*(1-lockOn),0);
            lens.localScale=Vector3.one*(open?1.65f:1+.13f*lockOn);
            if(left){
                float lift=wave*.042f+Max(0,spread)*.17f;
                left.localPosition=podHome+new Vector3(spread*.28f,lift,.094f*lockOn-.21f*kick);
                right.localPosition=Vector3.Scale(left.localPosition,new Vector3(-1,1,1));
                left.localRotation=right.localRotation=Quaternion.Euler(-9*(1-lockOn)+21*kick+(open?19:0),0,0);
            }
            if(barrel)barrel.localPosition=railHome+Vector3.forward*(.23f*lockOn-.26f*kick);
            if(wingL){
                float bank=tailL?8+spread*29+wave*4:9+wave*6+lockOn*16;
                float swing=tailL?spread*17:lockOn*11;
                wingL.localRotation=Quaternion.Euler(0,-swing,bank);
                wingR.localRotation=Quaternion.Euler(0,swing,-bank);
                if(tailL){
                    tailL.localRotation=Quaternion.Euler(0,-22-swing,-9-spread*10);
                    tailR.localRotation=Quaternion.Euler(0,22+swing,9+spread*10);
                }
            }
            if(crown){
                // Integrate speed changes to avoid snapping at phase boundaries.
                crown.Rotate(0,dt*(feet!=null?(wind>0?570:125):open?25:sweep?315:stage*64),0);
                crown.localPosition=crownHome+Vector3.up*(tailL?.14f+.068f*wave+.18f*spread:.028f*lockOn);
            }
            if(feet!=null){
                lockOn=wind>0?.55f+.45f*Sin(49*clock):0;
                for(int i=0;i<4;i++){
                    var axis=Vector3.Cross(Vector3.up,feet[i].localPosition).normalized;
                    float step=Sin(clock*18+phase+(i%2)*PI);
                    feet[i].localRotation=Quaternion.AngleAxis(wind>0?-34:step*19,axis);
                }
            }
            tint.SetFloat(Lock,lockOn*(.84f+.16f*Cos(clock*36)));
            tint.SetFloat(Flash,Clamp01(hit*6));
            foreach(var r in surfaces)r.SetPropertyBlock(tint);
        }
    }
}
