using UnityEngine;
using System;
using System.Collections.Generic;

namespace SkyDeck
{
    // 场景里的边界、障碍和机关清单。同文件定义可序列化的机关记录。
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
        public const string Directory="Assets/Demos/ALISGame/Adventure/Areas/";
        public static string Path(int id)=>Directory+Scenes[id]+".unity";
        public bool Annex => RoomModel.HasAnnex(index);

        internal RoomModel Bind()
        {
            var devices = new List<DeviceModel>(stations.Count);
            foreach (var station in stations)
                devices.Add(DeviceView.Bind(station));
            return new RoomModel(index, limits, walls, devices);
        }

        // Editor layout checks use the current authored transforms.
        public bool Solid(Vector3 p, float radius) => Bind().Solid(p, radius);
    }
}
