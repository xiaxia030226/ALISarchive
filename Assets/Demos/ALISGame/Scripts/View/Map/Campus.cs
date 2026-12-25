using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    // The sentinel arena remains at the origin so its attack patterns retain their coordinates.
    public sealed class Campus : MonoBehaviour
    {
        public static Vector3 P(float x,float z)=>new Vector3(x,0,z);
        internal static readonly Vector3[] Centers={P(-140,0),P(-112,0),P(-84,-24),P(-56,-24),
            P(-56,0),P(-28,0),P(0,0),P(-84,0),P(-28,-24)};
        internal static readonly Vector3 Power=P(-56,-24);
        readonly List<Rect> walls=new List<Rect>();
        readonly List<GameObject> powered=new List<GameObject>();
        readonly List<Renderer> fade=new List<Renderer>();
        MaterialPropertyBlock block;
        readonly List<Rect> paths=new List<Rect>();
        Material tiles;
        Transform group;

        GameObject bossGate;
        readonly GameObject[] relays=new GameObject[2];
        internal static Vector3 Relay(int i)=>P(-55,i==0 ? -4:4);
        internal void SyncRelays(Progress state)
        {
            for(int i=0;i<2;i++)
                if(relays[i])SetPower(relays[i],state.Has(i+5,state.gates));
        }
        static void SetPower(GameObject item,bool power)
        {
            foreach(Transform child in item.transform)
                if(child.name=="On"||child.name=="Off")child.gameObject.SetActive((child.name=="On")==power);
        }

        bool live,locked;
        internal int Area(Vector3 pos)
        {
            int result=0;
            for(int i=1;i<Centers.Length;i++)
                if((pos-Centers[i]).sqrMagnitude<(pos-Centers[result]).sqrMagnitude)result=i;
            return result;
        }
        internal static GameObject Art(string key,Transform parent,Vector3 p)
        {
            var prefab=Resources.Load<GameObject>("ALISGame/SingleMap/"+key);
            if(!prefab)return null;
            var o=Instantiate(prefab,parent,false);
            o.name=key;o.transform.position=p;
            return o;
        }
        GameObject Place(string key,float x,float z,bool switched=false)
        {
            var obj=Art(key,group,P(x,z));
            if(!obj)return null;
            if(switched)powered.Add(obj);
            foreach(Transform child in obj.transform)
                if(child.name=="Roof"||child.name=="FrontWall")
                    fade.AddRange(child.GetComponentsInChildren<Renderer>());
            return obj;
        }
        static Rect Box(float x,float z,float w,float h)=>new Rect(x-w/2,z-h/2,w,h);
        void Floor(float x,float z,float w,float h)
        {
            paths.Add(Box(x,z,w,h));
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(group,false);
            go.transform.position=P(x,z)-Vector3.up*.16f;
            go.transform.localScale=new Vector3(w,.3f,h);
            go.GetComponent<Renderer>().sharedMaterial=tiles;
            go.name="Walkway";
        }
        void Building(string key,float x,float z)
        {
            Place(key,x,z);
            walls.Add(Box(x,z+3,8,.25f));
            foreach(int side in new[]{-1,1})
            {
                walls.Add(Box(x+side*4,z,.25f,6));
                walls.Add(Box(x+side*2.6f,z-3,2.8f,.25f));
            }
        }
        internal RoomModel Build()
        {
            block=new MaterialPropertyBlock();
            tiles=new Material(Shader.Find("Standard")){color=new Color(.54f,.72f,.83f)};
            Art("CampusGround",transform,Vector3.zero);
            for(int i=0;i<Centers.Length;i++)
            {
                group=new GameObject(Sector.Titles[i]).transform;
                group.SetParent(transform,false);group.position=Centers[i];
                float x=group.position.x,z=group.position.z;
                Floor(x,z,24,16);
                if(z==0 && x<0 || i==2) Floor(x+14,z,4,5);
                if(i==2||i==3||i==8)Floor(x,-12,4,8);
                switch(i)
                {
                    case 0: Building("Club",x,3); break;
                    case 1: Place("Cover",x,-2);walls.Add(Box(x,-2,2,1));break;
                    case 7: Place("Plaza",x,3);walls.Add(Box(x,3,3,3));break;
                    case 2: Place("Court",x,z+5);break;
                    case 3:
                        Building("Warehouse",x,z);
                        Place("PowerBox",x,z,true);
                        foreach(int dx in new[]{-9,9})foreach(int dz in new[]{-3,3})
                        {Place("Shelf",x+dx,z+dz);walls.Add(Box(x+dx,z+dz,4,1));}
                        break;
                    case 4:
                        Place("Gate",-70,0,true)?.transform.Rotate(0,90,0);
                        var ramp=Place("Ramp",-56,-12,true);
                        if(ramp)ramp.transform.localScale=new Vector3(1,.02f,1);
                        Place("PowerBox",-59,-3,true);
                        for(int k=0;k<2;k++)relays[k]=Place("PowerBox",Relay(k).x,Relay(k).z);
                        foreach(int dx in new[]{1,6,10})
                        {
                            int dz=dx==6 ? -1 : 1;
                            Place("Cover",x+dx,dz);walls.Add(Box(x+dx,dz,2,1));
                            Place("Bridge",x+dx,5);
                        }
                        break;
                    case 5:Place("Repair",x,2);break;
                    case 8:Place("Challenge",x,z+5);break;
                    case 6:
                        Place("BlueTower",0,7);
                        bossGate=Place("Gate",-12,0);
                        if(bossGate)bossGate.transform.Rotate(0,90,0);
                        break;
                }
            }
            group=transform;
            for(int z=-24;z<0;z++)Place("Cable",-84,z,true);
            for(int x=-84;x< -61;x++)Place("Cable",x,-24,true)?.transform.Rotate(0,90,0);
            for(int z=-29;z< -24;z++)Place("Cable",-61,z,true);
            for(int x=-61;x< -56;x++)Place("Cable",x,-29,true)?.transform.Rotate(0,90,0);
            for(int x=-84;x< -70;x++)Place("Cable",x,0,true)?.transform.Rotate(0,90,0);
            for(int z=-29;z< -24;z++)Place("Cable",-56,z,true);
            return new RoomModel(0,new Vector2(160,40),walls,new DeviceModel[0]){campus=this};
        }
        void OnDestroy(){if(tiles)Destroy(tiles);}
        internal bool Blocked(Vector3 p,float r)
        {
            if(!live && (Abs(p.x+70)<r+.24f&&Abs(p.z)<4 || Abs(p.z+12)<r+.24f&&Abs(p.x+56)<4))return true;
            if(locked && Abs(p.x+12)<r+.2f && Abs(p.z)<4)return true;
            return !Inside(p.x+r,p.z)||!Inside(p.x-r,p.z)||!Inside(p.x,p.z+r)||!Inside(p.x,p.z-r);
        }
        bool Inside(float x,float z)
        {
            foreach(var path in paths) if(path.Contains(new Vector2(x,z)))return true;
            return false;
        }
        internal void Switch(bool power,bool boss)
        {
            live=power;locked=boss;
            if(bossGate)bossGate.SetActive(boss);
            foreach(var item in powered)SetPower(item,power);
        }
        internal void Occlusion(Vector3 pos)
        {
            foreach(var r in fade)
            {
                Vector3 d=pos-r.transform.parent.position;
                float value=Abs(d.x)<4.6f && d.z> -3.6f && d.z<6 ? .09f:1;
                r.GetPropertyBlock(block);block.SetFloat("_Fade",value);r.SetPropertyBlock(block);
            }
        }

    }
}
