using System.Collections.Generic;
using UnityEngine;

namespace SkyDeck
{
    // Mesh names follow the same emblem keys as the inventory atlas.
    internal sealed class CoreDropView
    {
        static readonly Dictionary<string,Mesh> meshes = new Dictionary<string,Mesh>();
        static Material paint;
        readonly MeshFilter model;
        readonly float start, height;
        readonly Vector3 target;
        bool landed;
        public bool Visible => model && model.gameObject.activeSelf;
        public float Elevation => Visible ? model.transform.position.y : 0;

        public static Emblem Icon(int id) => id switch
        {
            1 => Emblem.Blast, 2 => Emblem.Repair, 3 => Emblem.Guard, _ => Emblem.Core
        };

        static Mesh Part(string name)
        {
            if (!meshes.TryGetValue(name,out var mesh) || !mesh)
                foreach(var item in Resources.LoadAll<Mesh>("ALISGame/Chapter/CoreDrops"))
                    meshes[item.name]=item;
            return meshes[name];
        }

        public CoreDropView(Transform parent,int core,Vector3 position,float clock,float delay,bool chassisOnly=false)
        {
            var key=chassisOnly ? "Chassis" : Icon(core).ToString();
            var obj=new GameObject("Core | "+key);
            obj.transform.SetParent(parent,false);
            model=obj.AddComponent<MeshFilter>();
            model.sharedMesh=Part(key);
            if(!paint) paint=Resources.Load<Material>("ALISGame/Chapter/SpecialistPaint");
            obj.AddComponent<MeshRenderer>().sharedMaterial=paint;
            target=BattleMath.Flat(position)+Vector3.up*.018f;
            start=clock+delay;
            height=Mathf.Clamp(position.y-.25f,.44f,1.35f);
            Tick(clock);
        }

        public void Tick(float clock)
        {
            if(landed) return;
            float age=clock-start;
            model.gameObject.SetActive(age>=0);
            if(age<0) return;
            // Vertical ballistic fall followed by one low rebound. The final pivot is fixed.
            float flight=(2f+Mathf.Sqrt(4+36*height))/18f;
            float bounce=age-flight;
            float y=bounce<0 ? height+age*(2-9*age) : Mathf.Max(0,bounce*(1.64f-9*bounce));
            float spin=Mathf.Clamp01(1-age/flight);
            model.transform.SetPositionAndRotation(target+Vector3.up*y,Quaternion.Euler(0,180+94*spin,-23*spin));
            landed=bounce>=1.64f/9;
        }

        public void LeaveChassis()
        {
            model.sharedMesh=Part("Chassis");
            model.transform.SetPositionAndRotation(target,Quaternion.identity);
            model.gameObject.SetActive(true);
            landed=true;
        }

        public void Remove()
        {
            if(!model) return;
            landed=true;
            model.gameObject.SetActive(false);
            if(Application.isPlaying) Object.Destroy(model.gameObject);
            else Object.DestroyImmediate(model.gameObject);
        }
    }
}
