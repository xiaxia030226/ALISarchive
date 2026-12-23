using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    // 同一个角色组件的翻滚部分，保存姿态、处理身体翻转和武器朝向。
    public sealed partial class Gunner
    {
        DodgeRoll roll;

        public void BeginRoll(Vector3 direction)=>roll.Begin(direction);
        public void AnimateRoll(float dt)=>roll.Apply(dt);

        // The hip and railgun are siblings. The body rolls about the travel
        // axis while the gun banks about its bore, preserving its firing line.
        sealed class DodgeRoll
        {
            const float Duration=.33f;
            readonly Transform actor,hip,head,halo,leftFoot,rightFoot;
            readonly Transform weapon,muzzle,forelock,tuft;
            readonly Transform[] hair=new Transform[15];
            readonly Transform[] bones;
            readonly PoseData[] folded,basePose;
            readonly Quaternion foldedHip;
            Vector3 axis;
            Quaternion facing;
            float age=Duration,bankSign;
            bool applied;
            PoseData gunPose;
            public bool Active=>age<Duration;

            public DodgeRoll(Transform actor,Transform[] joints){
                this.actor=actor;
                Transform Find(string key)=>System.Array.Find(joints,t=>t.name==key);
                hip=Find("Bip001 Pelvis");
                head=Find("Bip001 Head");
                halo=Find("HaloRoot");
                weapon=Find("Bip001_Weapon");
                muzzle=Find("fire_01");
                forelock=Find("bone_hair_l_04");
                tuft=Find("bone_hair_l_07");
                leftFoot=Find("Bip001 L Foot");
                rightFoot=Find("Bip001 R Foot");
                bones=hip.GetComponentsInChildren<Transform>(true);
                basePose=new PoseData[bones.Length];
                folded=new PoseData[bones.Length];
                SaveBase();

                // Author a tucked pose once from Normal_Idle. In the gunner's
                // sideways stance her knees face local +X, the rifle points +Z.
                void Point(Transform bone,Transform tip,Vector3 direction){
                    var target=actor.TransformDirection(direction);
                    bone.rotation=Quaternion.FromToRotation(tip.position-bone.position,target)*bone.rotation;
                }
                var bendAxis=actor.forward;
                Find("Bip001 Spine").Rotate(bendAxis,-31,Space.World);
                Find("Bip001 Spine1").Rotate(bendAxis,-17,Space.World);
                head.Rotate(bendAxis,-12,Space.World);
                foreach(string side in new[]{"L","R"}){
                    float s=side=="L"?1:-1;
                    string key="Bip001 "+side+" ";
                    Transform knee=Find(key+"Calf"),elbow=Find(key+"Forearm");
                    Point(Find(key+"Thigh"),knee,new Vector3(1,.16f,s*.23f));
                    Point(knee,Find(key+"Foot"),new Vector3(-.8f,-1,s*.04f));
                    Point(Find(key+"UpperArm"),elbow,new Vector3(.42f,-1,.36f*s));
                    Point(elbow,Find(key+"Hand"),new Vector3(.38f,-.45f,-s));
                }
                // Bend the long rear strands around the back rather than letting
                // a straight metre-long tail strike the ground when inverted.
                int index=0;
                foreach(string strand in new[]{"l","m","r"}){
                    string key="bone_hair_b_"+strand+"_0";
                    for(int i=1;i<=5;i++)hair[index++]=Find(key+i);
                    for(int i=1;i<=4;i++){
                        float a=(i-2.5f)*.79f;
                        Point(Find(key+i),Find(key+(i+1)),new Vector3(Sin(a),-Cos(a),0));
                    }
                }
                foldedHip=Quaternion.Inverse(actor.rotation)*hip.rotation;
                for(int i=0;i<bones.Length;i++)folded[i]=new PoseData(bones[i]);
                Restore();
            }

            public void Begin(Vector3 direction){
                axis=Vector3.Cross(Vector3.up,direction).normalized;
                facing=actor.rotation;
                bankSign=Vector3.Dot(axis,actor.forward)<0?-1:1;
                age=0;
            }
            void SaveBase(){
                gunPose=new PoseData(weapon);
                for(int i=0;i<bones.Length;i++)basePose[i]=new PoseData(bones[i]);
                applied=true;
            }
            // Restore before sampling the next locomotion clip so its crossfade
            // never captures an inverted pose, including after death or travel.
            // 先撤销翻滚叠加，避免下一次动画混合把倒立姿态当成起点。
            public void Restore(){
                if(!applied)return;
                gunPose.Restore(weapon);
                for(int i=0;i<bones.Length;i++)basePose[i].Restore(bones[i]);
                applied=false;
            }
            public void Cancel(){
                Restore();
                age=Duration;
            }

            static void BendAbove(Transform joint,Vector3 segment,float minY){
                float rise=minY-joint.position.y;
                if(segment.y>=rise)return;
                var flat=Vector3.ProjectOnPlane(segment,Vector3.up);
                if(flat.sqrMagnitude<.00001f)flat=Vector3.forward;
                var target=flat.normalized*Sqrt(Max(0,segment.sqrMagnitude-rise*rise))+Vector3.up*rise;
                joint.rotation=Quaternion.FromToRotation(segment,target)*joint.rotation;
            }

            public void Apply(float dt){
                age=Min(Duration,age+dt);
                if(age>=Duration)return;
                SaveBase();
                float phase=age/Duration;
                float tuck=SmoothStep(0,1,phase/.20f)*SmoothStep(0,1,(1-phase)/.32f);
                float turn=SmoothStep(0,1,phase/.82f);
                var haloPos=halo.position;
                var haloRot=halo.rotation;
                for(int i=1;i<bones.Length;i++)folded[i].BlendFrom(bones[i],tuck);
                var spin=Quaternion.AngleAxis(360*turn,axis);
                hip.rotation=spin*Quaternion.Slerp(hip.rotation,facing*foldedHip,tuck);

                // Centre rotation between the pelvis and head, and clear the floor
                // at the head, seat and feet without moving the gameplay root.
                var skull=head.position-head.right*.21f;
                var middle=(skull-hip.position)*.51f;
                float height=Max(.63f-middle.y,.51f+hip.position.y-skull.y);
                float fringeY=Min(forelock.position.y-.30f*forelock.right.y,tuft.position.y-.17f*tuft.right.y);
                height=Max(height,hip.position.y-fringeY+.12f);
                height=Max(height,.14f+hip.position.y-Min(leftFoot.position.y,rightFoot.position.y));
                var center=actor.position-actor.right*.24f;
                hip.position=Vector3.Lerp(hip.position,center-new Vector3(middle.x,0,middle.z)+Vector3.up*height,tuck);
                for(int i=0;i<hair.Length;i+=5){
                    // Bend each chain from root to tip, keeping segment lengths.
                    for(int j=0;j<4;j++){
                        var joint=hair[i+j];
                        BendAbove(joint,hair[i+j+1].position-joint.position,actor.position.y+.22f);
                    }
                    // The last bone has no child, but the mesh extends past it.
                    var end=hair[i+4];
                    BendAbove(end,-end.right*.56f,actor.position.y+.22f);
                }
                var bore=(muzzle.position-weapon.position).normalized;
                weapon.rotation=Quaternion.AngleAxis(360*turn*bankSign,bore)*weapon.rotation;
                halo.SetPositionAndRotation(Vector3.Lerp(haloPos,center+Vector3.up*1.57f,tuck),haloRot);
            }
        }
    }
}
