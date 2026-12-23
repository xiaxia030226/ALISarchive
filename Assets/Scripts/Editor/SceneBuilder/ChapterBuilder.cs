using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    // 创建章节入口和区域，配置门与机关，支持 Windows 构建。
    public static partial class ChapterBuilder
    {
        const string Entry="Assets/Scenes/Adventure.unity", Training="Assets/Scenes/SkyDeck.unity";
        const string Generated="Assets/Adventure/Generated/";
        const int white=0xf6fcff, steel=0x80a2bd, ink=0x233456, blue=0x168cdc, gold=0xffb532, cyan=0x54edff, pink=0xff729b;
        static Material day,light;
        static Sector room;
        static int id,accent;
        static DeckMesh m;
        static GameObject Bake(string name,Transform parent=null,bool lit=false,bool cast=true)
            =>m.Bake(name,lit?light:day,parent,cast,Generated);
        static string[] Paths=>new[]{Entry}.Concat(Enumerable.Range(0,Sector.Scenes.Length).Select(Sector.Path)).ToArray();

        [MenuItem("Sky Deck/Rebuild chapter one")]
        static void Rebuild(){
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()&&EditorUtility.DisplayDialog("Chapter 1",
                "Back up Adventure, its areas and generated meshes to LocalBackups, then replace them?","Rebuild","Cancel"))Create();
        }
        public static void Create(){
            var settings = SceneRebuild.Prepare(Entry, Paths, Generated);
            Directory.CreateDirectory(Generated);
            Directory.CreateDirectory(Sector.Directory);
            AssetDatabase.Refresh();
            day=AssetDatabase.LoadAssetAtPath<Material>("Assets/SkyDeck/Generated/Ceramic.mat");
            light=AssetDatabase.LoadAssetAtPath<Material>("Assets/SkyDeck/Generated/Light.mat");
            var world=EditorSceneManager.OpenScene(Training);
            var battle=Object.FindObjectOfType<DeckBattle>();
            var mode=battle.gameObject.AddComponent<Expedition>();
            settings.Apply(battle);
            var campus=world.GetRootGameObjects().Single(t=>t.name.StartsWith("Skyline"));
            Object.DestroyImmediate(campus);
            battle.guard.SetActive(false);battle.scout.SetActive(false);
            mode.mine=ChapterArt.Robot("Mine");
            mode.sniper=ChapterArt.Robot("Marksman");
            mode.sentinel=ChapterArt.Robot("Sentinel");
            battle.view.transform.rotation=Quaternion.Euler(38,14,0);
            EditorSceneManager.SaveScene(world,Entry,true);
            for(id=0;id<Sector.Scenes.Length;id++){
                world=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                room=new GameObject(Sector.Scenes[id]).AddComponent<Sector>();room.index=id;
                accent=new[]{0x24bfae,0xeb78a5,blue,0xe79031,0x0fbddc,0x2bc89c,0xf14e67,0x3d9ef4,0xff623c}[id];
                if(id==2){
                    var training=EditorSceneManager.OpenScene(Training,OpenSceneMode.Additive);
                    var court=training.GetRootGameObjects().Single(t=>t.name.StartsWith("Skyline"));
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(court,world);
                    court.transform.SetParent(room.transform);
                    EditorSceneManager.CloseScene(training,true);
                    room.limits=new Vector2(14.8f,5.62f);
                }else MakeArea();
                Place();
                EditorSceneManager.SaveScene(world,Sector.Path(id));
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(Entry);
            var managed = Paths.Concat(new[]{Training}).ToArray();
            EditorBuildSettings.scenes = managed.Select(path => new EditorBuildSettingsScene(path,true))
                .Concat(EditorBuildSettings.scenes.Where(s => !managed.Contains(s.path))).ToArray();
        }
        [MenuItem("Sky Deck/Build chapter one for Windows")]
        public static void Build(){
            var report=BuildPipeline.BuildPlayer(Paths,"Build/Adventure/Adventure.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
            if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new System.Exception("Chapter build failed");
        }
        static void Place(){
            float edge=room.limits.x-1.35f;
            void Link(int to,float x,float z=0)=>Put(Device.Exit,to,x,z);
            switch(id){
                case 0:Put(Device.Clinic,0,-5,1);Link(1,edge);Put(Device.Lift,6,0,-4.3f);break;
                case 1:Link(0,-edge);Link(2,edge);Link(7,0,9);Put(Device.Cache,4,1.52f,7.68f);break;
                case 2:Link(1,-edge);Link(4,edge);Link(3,0,-4.7f);Put(Device.Cache,0,6,3.9f);break;
                case 3:Link(2,-edge);Put(Device.Archive,0,9,0);Put(Device.Cache,1,0,8.5f);break;
                case 4:Link(2,-edge);Link(5,edge);Put(Device.Switch,5,-5,4.8f);Put(Device.Switch,6,6,-4.75f);
                    Put(Device.Cache,2,0,8.5f);Put(Device.Beam,0,-3.1f,0);Put(Device.Beam,1,3.1f,0);break;
                case 5:Link(8,0,-4.45f);Link(4,-edge);Link(6,edge);Put(Device.Clinic,0,-2,1);Put(Device.Cache,3,6.7f,-3.3f);break;
                case 6:Link(5,-edge);Put(Device.Lift,0,0,-4.72f);Put(Device.Core,0,0,0);break;
                case Sector.Trial:Link(5,-edge);break;
                case 7:Link(1,-edge);Put(Device.Console,0,5.4f,0);break;
            }
            if(room.Annex)Put(Device.Barrier,id,0,room.limits.y);
        }
        static void Put(Device type,int key,float x,float z){
            m=new DeckMesh();
            int c=key==Sector.Trial?0xff623c:type==Device.Clinic?0x2adeb2:type==Device.Lift?0xae7bff:type==Device.Exit?blue:gold;
            if(type==Device.Barrier){
                c=id==1?0x06c8ed:id==3?gold:0xbb6eff;
                for(int k=0;k<4;k++)m.Box(0,.22f+k*.37f,0,4.98f,.089f,.14f,c);
                for(int k=-1;k<=1;k+=2){
                    m.Box(2.4f*k,.84f,0,.2f,1.68f,.43f,ink);
                    m.Box(2.4f*k,1.68f,0,.25f,.19f,.5f,c);
                    m.Box(k*.235f,.76f,-.1f,.095f,.84f,.08f,white,0,0,-35*k);
                }
            }else if(type==Device.Beam){
                m.Box(0,.46f,0,.14f,.1f,6.4f,0xff285b);
                m.Box(0,.53f,0,.045f,.06f,6.4f,0xffdc92);
            }else{
                m.Ring(0,.048f,0,.95f,.854f,c,48);
                m.Ring(0,.05f,0,.78f,.75f,white,48);
                if(type==Device.Exit||type==Device.Lift){
                    m.At(0,0,Abs(x)>.5f?(x>0?90:-90):(z<0?180:0));
                    for(int s=-1;s<=1;s+=2){
                        m.Box(s*.96f,.73f,.5f,.24f,1.46f,.48f,ink);
                        m.Box(s*.96f,1.45f,.5f,.26f,.16f,.5f,c);
                        m.Box(s*.96f,.85f,.24f,.13f,.85f,.04f,cyan);
                        for(int k=0;k<2;k++)m.Box(s*.22f,.064f,.25f-k*.55f,.15f,.045f,.6f,c,-53*s);
                    }
                }else if(type==Device.Cache){
                    m.Box(0,.32f,0,1.22f,.62f,.83f,ink);
                    m.Box(0,.63f,0,1.25f,.23f,.86f,c);
                    for(int s=-1;s<=1;s+=2)m.Box(s*.436f,.41f,0,.14f,.76f,.88f,white);
                    m.Box(0,.48f,-.45f,.24f,.24f,.095f,cyan);
                }else if(type==Device.Switch||type==Device.Core){
                    m.Box(0,.25f,0,.15f,.5f,.15f,ink);
                    m.Box(0,.93f,0,.71f,.71f,.71f,c,45,0,45);
                    m.Box(0,.93f,-.56f,.28f,.28f,.07f,white,0,0,45);
                }else{
                    m.Box(0,.51f,0,.78f,1.02f,.6f,ink);
                    m.Box(0,1.19f,0,1.12f,.86f,.24f,white,0,-10);
                    m.Box(0,1.19f,-.14f,.99f,.7f,.09f,c,0,-10);
                    m.Box(0,1.19f,-.225f,.48f,.12f,.07f,white);
                    m.Box(0,1.19f,-.23f,.12f,.48f,.07f,white);
                    m.Box(0,.79f,-.32f,1,.11f,.42f,steel);
                }
            }
            string prefix = id == Sector.Trial || key == Sector.Trial ? "Trial " : "";
            var obj=Bake(prefix+type+" "+key,room.transform,type==Device.Beam);
            obj.transform.position=new Vector3(x,0,z);
            room.stations.Add(new Station{type=type,id=key,model=obj.transform});
        }
    }
}
