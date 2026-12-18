using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;

namespace SkyDeck
{
    public static class DeckBuilder
    {
        const string folder="Assets/SkyDeck/Generated/";
        const string source="Assets/Art/Aris_Original/Aris_Original";
        const string scene="Assets/Scenes/SkyDeck.unity";
        static Material Mat(string key,float unlit=0,bool actor=false)
        {
            string path=folder+key+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){
                m=new Material(Shader.Find("SkyDeck/Daylight"));
                AssetDatabase.CreateAsset(m,path);
            }
            m.SetFloat("_Unlit",unlit);
            m.SetFloat("_Face",actor?1:0);
            if(actor){
                m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Aris_Original/"+key+".png");
                m.SetFloat("_Smile",key.EndsWith("EyeMouth")?1:0);
                m.SetFloat("_Edge",key.EndsWith("Body")||key.EndsWith("Weapon")||key.EndsWith("Hair")?.0022f:0);
                m.SetColor("_Tint",key.EndsWith("Halo")?new Color(.28f,.89f,1):key.EndsWith("Eyebrow")?new Color(.17f,.18f,.3f):key.EndsWith("Glow")?new Color(.1f,.86f,1):Color.white);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        [MenuItem("Sky Deck/Rebuild generated scene")]
        static void Rebuild(){
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() &&
               EditorUtility.DisplayDialog("Rebuild SkyDeck","Overwrite the generated SkyDeck scene and meshes?","Rebuild","Cancel"))Create();
        }
        public static void Create()
        {
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            var world=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var sun=new GameObject("Morning sunlight").AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.transform.rotation=Quaternion.Euler(53,-38,0);
            sun.shadows=LightShadows.Soft;
            sun.shadowBias=.03f;
            sun.shadowNormalBias=.16f;
            RenderSettings.sun=sun;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=Color.white;
            var cam=new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag="MainCamera";
            cam.gameObject.AddComponent<AudioListener>();
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.54f,.84f,1);
            cam.orthographic=true;
            cam.orthographicSize=4.85f;
            var actor=new GameObject("Aris | Railgun").AddComponent<Gunner>();
            var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(source+".fbx"));
            PrefabUtility.UnpackPrefabInstance(model,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            actor.model=model.transform;
            model.transform.SetParent(actor.transform,false);
            model.transform.localScale=Vector3.one*190;
            foreach(var r in model.GetComponentsInChildren<Renderer>(true)){
                r.sharedMaterials=r.sharedMaterials.Select(m=>Mat(m.name,m.name.Contains("Face")||m.name.Contains("Eye")||m.name.Contains("Halo")||m.name.Contains("Glow")?1:.38f,true)).ToArray();
                if(r is SkinnedMeshRenderer skin)skin.updateWhenOffscreen=true;
            }
            var animator=model.GetComponent<Animator>();
            if(animator)Object.DestroyImmediate(animator);
            actor.Bind();
            actor.Pose(.2f,0,Vector3.zero,0,0,0);
            actor.transform.rotation=Quaternion.Euler(0,132,0);
            cam.transform.rotation=Quaternion.Euler(33,20,0);
            cam.transform.position=Vector3.up*.83f-cam.transform.forward*23;
            var day=Mat("Ceramic");
            day.SetColor("_Tint",new Color(.968f,.982f,1));
            var neon=Mat("Light",1);
            Campus.Make(day,neon);
            actor.transform.position=new Vector3(-3.5f,0,0);
            actor.transform.rotation=Quaternion.Euler(0,145,0);
            var scout=Campus.Drone(day,false);
            var guard=Campus.Drone(day,true);
            scout.transform.position=new Vector3(3,.87f,1.7f);
            guard.transform.position=new Vector3(5,.88f,-2);
            guard.transform.localScale=Vector3.one*1.24f;
            scout.transform.rotation=guard.transform.rotation=Quaternion.Euler(0,-90,0);
            var battle=new GameObject("Flight deck | Survival").AddComponent<DeckBattle>();
            battle.view=cam;battle.player=actor;battle.scout=scout;battle.guard=guard;
            var fx=new GameObject("Ion trails").AddComponent<PulseFX>();
            fx.lightMaterial=neon;battle.fx=fx;
            var m=new DeckMesh();m.Orb(0,0,0,1,1,1,0xffffff,12);
            var orb=m.Bake("Charge spark",neon,null,false);
            battle.orb=orb.transform;fx.ball=orb.GetComponent<MeshFilter>().sharedMesh;
            orb.SetActive(false);
            m=new DeckMesh();m.Box(0,0,0,1,1,1,0xffffff);
            var rod=m.Bake("Beam",neon,null,false);
            fx.rod=rod.GetComponent<MeshFilter>().sharedMesh;Object.DestroyImmediate(rod);
            m=new DeckMesh();m.Ring(0,0,0,1,.961f,0xffffff,72);
            var hoop=m.Bake("Pulse",neon,null,false);
            fx.hoop=hoop.GetComponent<MeshFilter>().sharedMesh;Object.DestroyImmediate(hoop);
            m=new DeckMesh();m.Orb(0,0,0,.17f,.17f,.17f,0xff294e);m.Orb(0,.068f,0,.121f,.128f,.121f,0xffdfa5);
            battle.bolt=m.Bake("Plasma",neon,null,false);battle.bolt.SetActive(false);
            m=new DeckMesh();
            m.Ring(0,.033f,0,.635f,.60f,0x00a5e9);
            m.Ring(0,.035f,0,.666f,.645f,0xffffff);
            m.Bake("Pilot marker",neon,actor.transform,false);
            EditorSceneManager.SaveScene(world,scene);
            AssetDatabase.SaveAssets();
        }
    }
}