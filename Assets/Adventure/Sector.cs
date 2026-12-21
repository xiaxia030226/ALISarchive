using UnityEngine;
using System;
using System.Collections.Generic;

namespace SkyDeck
{
    public enum Device { Exit, Clinic, Cache, Switch, Barrier, Core, Lift, Archive, Console, Beam }
    [Serializable]
    public class Station
    {
        public Device type;
        public int id;
        public Transform model;
        public Vector3 Point => model.position;
    }

    public sealed class Sector : MonoBehaviour
    {
        public const int Trial = 8;
        public int index;
        public Vector2 limits=new Vector2(12,6);
        public List<Rect> walls=new List<Rect>();
        public List<Station> stations=new List<Station>();
        public static readonly string[] Titles={"游戏开发部","教学楼屋顶","晴空训练场","物资仓库","空中连廊","维修站","安保中枢","中央广场","限时挑战"};
        public static readonly string[] Scenes={"Club","Rooftop","Court","Depot","Skywalk","Workshop","Sentinel","Plaza","Trial"};
        public const string Directory="Assets/Adventure/Areas/";
        public static string Path(int id)=>Directory+Scenes[id]+".unity";
        public bool Annex=>index==1||index==3||index==4;

        // Ground motion is resolved on each axis independently to slide along cover.
        public bool Solid(Vector3 p,float radius){
            if(Mathf.Abs(p.x)>limits.x-radius || p.z < -limits.y+radius)return true;
            if(p.z>limits.y-radius && (!Annex || Mathf.Abs(p.x)>2.45f-radius || p.z>limits.y+4-radius))return true;
            foreach(Rect w in walls)
                if(p.x>w.xMin-radius && p.x<w.xMax+radius && p.z>w.yMin-radius && p.z<w.yMax+radius)return true;
            foreach(var s in stations)
                if(s.type==Device.Barrier && s.model.gameObject.activeSelf && Mathf.Abs(p.z-s.Point.z)<.13f+radius && Mathf.Abs(p.x)<2.6f)return true;
            return false;
        }
        public Vector3 Slide(Vector3 p,Vector3 step){
            int n=Mathf.Max(1,Mathf.CeilToInt(step.magnitude/.18f));
            step/=n;
            while(n-->0){
                if(!Solid(p+Vector3.right*step.x,.35f))p.x+=step.x;
                if(!Solid(p+Vector3.forward*step.z,.35f))p.z+=step.z;
            }
            return p;
        }
    }
}
