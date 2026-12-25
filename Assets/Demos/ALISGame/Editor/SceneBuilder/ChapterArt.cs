using UnityEditor;
using UnityEngine;
using System.IO;

namespace SkyDeck
{
    // 取章节点位需要的美术资源并放置模型。
    // Imported FBX parts have metre-scale pivots. The campus file is an exploded
    // source sheet, so keep the module mesh but discard its sheet position.
    static class ChapterArt
    {
        const string Folder="Assets/Demos/ALISGame/Art/Chapter/";
        public static Texture2D Paint=>AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"AcademyPaint.png");
        static Material Coating(string name){
            string path=Folder+name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material)throw new FileNotFoundException(path);
            return material;
        }
        static GameObject Source(string name){
            string file=Folder+name+".fbx";
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(file);
            if(!model)throw new FileNotFoundException(file);
            return model;
        }

        public static GameObject Robot(string name,bool active=false){
            var obj=Object.Instantiate(Source(name));
            obj.name=name;
            var coat=Coating("Security");
            foreach(var r in obj.GetComponentsInChildren<Renderer>())r.sharedMaterial=coat;
            obj.AddComponent<SecurityRig>();
            obj.SetActive(active);
            return obj;
        }

        public static void Place(Transform parent,string name,float x,float z,float yaw=0,float y=0){
            var part=Source("CampusKit").transform.Find(name);
            if(!part)throw new InvalidDataException("Missing campus module "+name);
            var o=new GameObject(name);
            o.transform.SetParent(parent,false);
            o.transform.localPosition=new Vector3(x,y,z);
            o.transform.localRotation=Quaternion.Euler(0,180+yaw,0);
            o.AddComponent<MeshFilter>().sharedMesh=part.GetComponent<MeshFilter>().sharedMesh;
            o.AddComponent<MeshRenderer>().sharedMaterial=Coating("Campus");
        }
    }
}
