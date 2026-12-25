using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyDeck
{
    // 烘焙和安装侦察机预制体，校正武器朝向。
    public static class ScoutBuilder
    {
        const string Base="Assets/Demos/ALISGame/Art/Scout/CS01";
        public static GameObject InstantiateScout(){
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Base+".prefab");
            return (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        }

        [MenuItem("Sky Deck/Rebuild CS-01 scout prefab")]
        public static void Bake(){
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Base+".fbx");
            if(!source)throw new FileNotFoundException(Base+".fbx");
            var shader=Shader.Find("SkyDeck/Scout");
            var coating=AssetDatabase.LoadAssetAtPath<Material>(Base+".mat");
            if(!coating){
                coating=new Material(shader);
                AssetDatabase.CreateAsset(coating,Base+".mat");
            }
            var paint=AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"_Albedo.png");
            if(!paint)throw new FileNotFoundException(Base+"_Albedo.png");
            coating.mainTexture=paint;
            coating.SetTexture("_AcademyPaint",ChapterArt.Paint);
            EditorUtility.SetDirty(coating);
            var root=new GameObject("CS01");
            try{
                var drone=root.AddComponent<ScoutFlight>();
                var model=Object.Instantiate(source,root.transform,false);
                model.name="Fuselage";
                var nodes=model.GetComponentsInChildren<Transform>();
                Transform Part(string key)=>nodes.Single(t=>t.name==key);
                drone.left=Part("Fan_L");
                drone.right=Part("Fan_R");
                drone.optic=Part("Optic");
                drone.cannon=Part("Cannon");
                drone.surfaces=model.GetComponentsInChildren<Renderer>();
                foreach(var r in drone.surfaces)r.sharedMaterial=coating;

                // Centre the forward axis on the gun, independent of the FBX importer's handedness.
                var shell=Part("Airframe").GetComponent<Renderer>();
                float span=shell.bounds.size.x;
                if(span<.01f||drone.surfaces.Length!=5)throw new InvalidDataException("Incomplete CS01");
                if(drone.cannon.position.z<0)model.transform.rotation=Quaternion.Euler(0,180,0)*model.transform.rotation;
                model.transform.localScale*=1.88f/span;
                Physics.SyncTransforms();
                var barrel=drone.cannon.GetComponent<Renderer>().bounds;
                drone.muzzle=new GameObject("Muzzle").transform;
                drone.muzzle.SetParent(drone.cannon,false);
                drone.muzzle.position=new Vector3(0,barrel.center.y,barrel.max.z);
                if(drone.muzzle.position.z<.45f || drone.muzzle.position.z>.65f)
                    throw new InvalidDataException("Unexpected barrel "+barrel);
                PrefabUtility.SaveAsPrefabAsset(root,Base+".prefab");
            }finally{ Object.DestroyImmediate(root); }
            AssetDatabase.SaveAssets();
        }

        public static void Install(){
            Bake();
            foreach(var path in new[]{"Assets/Demos/ALISGame/Scenes/SkyDeck.unity","Assets/Demos/ALISGame/Scenes/Adventure.unity"}){
                var scene=EditorSceneManager.OpenScene(path);
                var battle=Object.FindObjectOfType<DeckBattle>();
                var old=battle.scout;
                battle.scout=InstantiateScout();
                battle.scout.transform.SetPositionAndRotation(old.transform.position,old.transform.rotation);
                battle.scout.SetActive(old.activeSelf);
                PrefabUtility.RecordPrefabInstancePropertyModifications(battle.scout);
                PrefabUtility.RecordPrefabInstancePropertyModifications(battle.scout.transform);
                Object.DestroyImmediate(old);
                EditorUtility.SetDirty(battle);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException(path);
            }
        }
    }
}
