using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;

namespace SkyDeck
{
    // 建立训练场及角色绑定，支持替换主角资源。
    public static class DeckBuilder
    {
        const string folder="Assets/Demos/ALISGame/Art/SkyDeck/Generated/";
        const string scene="Assets/Demos/ALISGame/Scenes/SkyDeck.unity";
        static Material Mat(string key,float unlit=0)
        {
            string path=folder+key+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){
                m=new Material(Shader.Find("SkyDeck/Daylight"));
                AssetDatabase.CreateAsset(m,path);
            }
            m.SetFloat("_Unlit",unlit);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void AttachRig(Gunner actor){
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(ArisuImporter.AssetPath);
            if(!source)throw new InvalidDataException("Import Arisu.glb and Arisu.aris before building the deck.");
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(source,actor.transform);
            actor.model=instance.transform;
            actor.model.localScale=Vector3.one*1.9f;
            actor.model.localPosition=Vector3.up*.03f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(actor.model);
            actor.clips=AssetDatabase.LoadAllAssetsAtPath(ArisuImporter.AssetPath).OfType<AnimationClip>()
                .OrderBy(clip=>clip.name,System.StringComparer.Ordinal).ToArray();
            EditorUtility.SetDirty(actor);
        }

        public static void ReplacePilot(){
            foreach(string file in new[]{scene,"Assets/Demos/ALISGame/Scenes/Adventure.unity"}){
                var world=EditorSceneManager.OpenScene(file);
                var actor=Object.FindObjectOfType<Gunner>();
                var old=actor.model;
                AttachRig(actor);
                if(old)Object.DestroyImmediate(old.gameObject);
                if(!EditorSceneManager.SaveScene(world))throw new IOException(file);
            }
        }

        [MenuItem("Sky Deck/Rebuild generated scene")]
        static void Rebuild(){
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() &&
               EditorUtility.DisplayDialog("Rebuild SkyDeck","Back up the SkyDeck scene and meshes to LocalBackups, then replace them?","Rebuild","Cancel"))Create();
        }
        public static void Create()
        {
            var settings = SceneRebuild.Prepare(scene, new[] { scene }, folder);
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
            AttachRig(actor);
            actor.transform.rotation=Quaternion.Euler(0,132,0);
            cam.transform.rotation=Quaternion.Euler(33,20,0);
            cam.transform.position=Vector3.up*.83f-cam.transform.forward*23;
            var day=Mat("Ceramic");
            day.SetFloat("_DeckTiles",1);
            day.SetTexture("_AcademyPaint",ChapterArt.Paint);
            day.EnableKeyword("_DECK_TILES");
            day.SetColor("_Tint",new Color(.968f,.982f,1));
            var neon=Mat("Light",1);
            Campus.Make(day,neon);
            actor.transform.position=new Vector3(-3.5f,0,0);
            actor.transform.rotation=Quaternion.Euler(0,145,0);
            var scout=ScoutBuilder.InstantiateScout();
            var guard=ChapterArt.Robot("Guard",true);
            scout.transform.position=new Vector3(3,.87f,1.7f);
            guard.transform.position=new Vector3(5,.88f,-2);
            guard.transform.localScale=Vector3.one*1.24f;
            scout.transform.rotation=guard.transform.rotation=Quaternion.Euler(0,-90,0);
            var battle=new GameObject("Flight deck | Survival").AddComponent<DeckBattle>();
            settings.Apply(battle);
            battle.portrait=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Demos/ALISGame/Art/ArisIcon.png");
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
            m=new DeckMesh();m.Housing(0,0,0,1,1,1,0xffffff,.16f);
            var plating=m.Bake("Plating",neon,null,false,"Assets/Demos/ALISGame/Art/Resources/ALISGame/Chapter/");
            Object.DestroyImmediate(plating);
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
