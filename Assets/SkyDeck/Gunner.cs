using UnityEngine;
using System.Collections.Generic;

namespace SkyDeck
{
    public sealed class Gunner : MonoBehaviour
    {
        public Transform model;
        [SerializeField] Transform[] joints;
        [SerializeField] Quaternion[] rotations;
        [SerializeField] Vector3[] positions;
        readonly Dictionary<string,Transform> nodes = new Dictionary<string,Transform>();
        readonly List<Transform> hair = new List<Transform>();
        Transform Bone(string key) => nodes[key];
        public Vector3 Muzzle => Bone("fire_01").position;

        // Retain the FBX rest pose even when the scene is saved in a ready stance.
        public void Bind()
        {
            joints = model.GetComponentsInChildren<Transform>(true);
            rotations = new Quaternion[joints.Length];
            positions = new Vector3[joints.Length];
            for(int i=0;i<joints.Length;i++){
                rotations[i]=joints[i].localRotation;
                positions[i]=joints[i].localPosition;
            }
            Index();
        }

        void Awake() => Index();
        void Index()
        {
            nodes.Clear(); hair.Clear();
            foreach(var t in joints){
                nodes[t.name]=t;
                if(t.name.StartsWith("bone_hair_b_") || t.name.StartsWith("bone_hair_l_")) hair.Add(t);
            }
        }

        void Turn(Transform t, float x, float y=0, float z=0)
        {
            t.rotation=transform.rotation * Quaternion.Euler(x,y,z) * Quaternion.Inverse(transform.rotation) * t.rotation;
        }

        void Arm(string side,Vector3 target,float sign)
        {
            var upper=Bone("Bip001 "+side+" UpperArm");
            var elbow=Bone("Bip001 "+side+" Forearm");
            var hand=Bone("Bip001 "+side+" Hand");
            float a=Vector3.Distance(upper.position,elbow.position);
            float b=Vector3.Distance(elbow.position,hand.position);
            Vector3 delta=target-upper.position;
            float d=Mathf.Clamp(delta.magnitude,.03f,a+b-.001f);
            Vector3 dir=delta.normalized;
            float along=(a*a-b*b+d*d)/(2*d);
            var pole=Vector3.ProjectOnPlane(transform.TransformDirection(new Vector3(sign,-.45f,-.65f)),dir).normalized;
            var bend=dir*along+pole*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            upper.rotation=Quaternion.FromToRotation(elbow.position-upper.position,bend)*upper.rotation;
            elbow.rotation=Quaternion.FromToRotation(hand.position-elbow.position,target-elbow.position)*elbow.rotation;
        }

        public void Pose(float clock,float stride,Vector3 motion,float kick,float charge,float dodge)
        {
            if(nodes.Count==0) Index();
            for(int i=0;i<joints.Length;i++){
                joints[i].SetLocalPositionAndRotation(positions[i],rotations[i]);
            }
            float speed=motion.magnitude;
            var direction=transform.InverseTransformDirection(motion);
            float breath=Mathf.Sin(clock*3.6f);
            float bob=.012f*breath+speed*(.049f*Mathf.Abs(Mathf.Sin(stride))-.023f)-.115f*dodge;
            Bone("Bip001").position+=Vector3.up*bob;
            for(int i=0;i<2;i++){
                float swing=(i==0?1:-1)*Mathf.Sin(stride);
                float lift=Mathf.Max(0,(i==0?1:-1)*Mathf.Cos(stride))*speed;
                string leg=i==0?"Bip001 L ":"Bip001 R ";
                Turn(Bone(leg+"Thigh"),-36*swing*direction.z-30*lift-22*dodge,0,32*swing*direction.x);
                Turn(Bone(leg+"Calf"),55*lift+43*dodge);
                Turn(Bone(leg+"Foot"),-18*lift);
            }
            Turn(Bone("Bip001 Spine"),8*speed+15*dodge-6*kick,29,-4*direction.x);
            Turn(Bone("Bip001 Head"),-11-7*speed,-22,2*breath);
            Turn(Bone("bone_hair_f_01"),0,0,6);
            for(int i=0;i<hair.Count;i++){
                Turn(hair[i],speed*6+3*Mathf.Sin(clock*4-i*.55f)+5*dodge,0,1.4f*Mathf.Sin(clock*3-i*.46f)-direction.x*4);
            }
            Turn(Bone("HaloRoot"),34);
            Bone("HaloRoot").position+=Vector3.up*(bob+.035f*Mathf.Sin(clock*2.7f));
            Transform weapon=Bone("Bip001_Weapon");
            Vector3 pivot=transform.TransformPoint(.337f,.67f+bob-.03f*speed,-.025f-.11f*kick);
            // The imported barrel points along model Y; both grips extend along -Z.
            var barrel=transform.rotation * Quaternion.Euler(6*speed-5*kick-3*charge,0,0);
            weapon.SetPositionAndRotation(pivot,barrel*Quaternion.LookRotation(Vector3.right,Vector3.forward)
                * Quaternion.Euler(-90,90,0));
            Arm("L",pivot+barrel*new Vector3(-.238f,.048f,.208f),-1);
            Arm("R",pivot+barrel*new Vector3(-.139f,.046f,-.195f),1);
        }
    }
}