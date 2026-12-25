using System.Collections.Generic;
using UnityEngine;

namespace SkyDeck
{
    // 恢复骨骼基础姿势，采样动作并混合跑动、武器和结算姿势。
    public sealed partial class Gunner : MonoBehaviour
    {
        public Transform model;
        public AnimationClip[] clips;
        public Vector3 Muzzle => muzzle.position;
        public float MuzzleOffset => transform.InverseTransformPoint(Muzzle).x;

        readonly Dictionary<string,AnimationClip> motions = new Dictionary<string,AnimationClip>();
        Transform muzzle;
        Transform[] joints, legs;
        PoseData[] rest, previous, step;
        string current;
        float transition, recovery, fireTime, outro;
        bool charged;

        struct PoseData
        {
            Vector3 position,scale;
            Quaternion rotation;
            public PoseData(Transform t){
                position=t.localPosition;rotation=t.localRotation;scale=t.localScale;
            }
            public void Restore(Transform t){
                t.SetLocalPositionAndRotation(position,rotation);
                t.localScale=scale;
            }
            public void BlendFrom(Transform t,float weight){
                t.SetLocalPositionAndRotation(Vector3.Lerp(t.localPosition,position,weight),
                    Quaternion.Slerp(t.localRotation,rotation,weight));
                t.localScale=Vector3.Lerp(t.localScale,scale,weight);
            }
        }

        void Awake(){
            foreach(var clip in clips)motions.Add(clip.name,clip);
            joints=model.GetComponentsInChildren<Transform>(true);
            rest=new PoseData[joints.Length];
            previous=new PoseData[joints.Length];
            var lower=new List<Transform>();
            for(int i=0;i<joints.Length;i++){
                Transform t=joints[i];
                rest[i]=new PoseData(t);
                if(t.name=="fire_01")muzzle=t;
                if(t.name=="Bip001 L Thigh"||t.name=="Bip001 R Thigh")
                    lower.AddRange(t.GetComponentsInChildren<Transform>(true));
            }
            legs=lower.ToArray();
            step=new PoseData[legs.Length];
            ResetPose();
            roll=new DodgeRoll(transform,joints);
        }

        public void ResetPose(){
            roll?.Cancel();
            current=null;
            recovery=outro=transition=fireTime=0;
            charged=false;
            Sample("Normal_Idle",0,0,false,0,true);
        }

        // Sample against the battle clock so pausing the map or a chip menu also freezes the rig.
        // 动作片段可能省略恒定通道，先恢复基准姿势以免继承上一个动作的残留。
        void Sample(string name,float time,float dt,bool running,float cycle,bool instant=false){
            if(instant || current!=name){
                transition=instant?0:.1f;
                if(!instant)for(int i=1;i<joints.Length;i++)previous[i]=new PoseData(joints[i]);
                current=name;
            }
            // Individual clips omit constant channels. Restore those before sampling.
            for(int i=0;i<joints.Length;i++)rest[i].Restore(joints[i]);
            bool layer=running && name!="Move_Ing";
            if(layer){
                motions["Move_Ing"].SampleAnimation(model.gameObject,cycle);
                for(int i=0;i<legs.Length;i++)step[i]=new PoseData(legs[i]);
                for(int i=1;i<joints.Length;i++)rest[i].Restore(joints[i]);
            }
            motions[name].SampleAnimation(model.gameObject,time);
            if(transition>0){
                transition=Mathf.Max(0,transition-dt);
                for(int i=1;i<joints.Length;i++)previous[i].BlendFrom(joints[i],transition*10);
            }
            if(layer)for(int i=0;i<legs.Length;i++)step[i].Restore(legs[i]);
        }

        public void Pose(float dt,float clock,float stride,Vector3 motion,float kick,float charge,bool shoot){
            roll.Restore();
            bool running=motion.sqrMagnitude>.01f&&!roll.Active;
            float cycle=Mathf.Repeat(stride/(2*Mathf.PI),1)*motions["Move_Ing"].length;
            recovery-=dt;
            if(shoot){
                charged=charge>=.75f;
                recovery=charged?.42f:.23f;
                fireTime=0;
            }
            if(charge>0&&!shoot){
                recovery=fireTime=0;
                if(charge<.28f)Sample("Normal_Attack_Start",charge/.28f*motions["Normal_Attack_Start"].length,dt,running,cycle);
                else Sample("Normal_Attack_Ing",(charge-.28f)*1.24f,dt,running,cycle);
            }else if(recovery>0){
                // Fire on the input frame. Use the railgun's big recoil only for a charged shot.
                Sample("Normal_Attack_Ing",charged?1.04f+fireTime*3.6f:fireTime*3,dt,running,cycle,shoot);
                fireTime+=dt;
            }else if(!running && recovery>-.18f && fireTime>0){
                Sample("Normal_Attack_End",-recovery/.18f*motions["Normal_Attack_End"].length,dt,false,0);
            }else if(running)Sample("Move_Ing",cycle,dt,false,0);
            else Sample("Normal_Idle",Mathf.Repeat(clock,motions["Normal_Idle"].length),dt,false,0);
            model.localPosition+=Vector3.back*(.085f*kick);
        }

        public void Finish(bool won,float dt){
            roll.Cancel();
            outro+=dt;
            if(!won)Sample("Vital_Death",Mathf.Min(outro,motions["Vital_Death"].length),dt,false,0);
            else if(outro<motions["Victory_Start"].length)Sample("Victory_Start",outro,dt,false,0);
            else Sample("Victory_End",Mathf.Repeat(outro-motions["Victory_Start"].length,motions["Victory_End"].length),dt,false,0);
        }
    }
}
