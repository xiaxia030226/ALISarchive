using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    // 同一特效组件的补充部分，生成残影、宝箱、碎片和必杀表现。
    public sealed partial class PulseFX
    {
        SkinnedMeshRenderer[] skins;
        Mesh[] snapshots;
        Material ghost,shock,cloak;
        internal Material CloakMaterial {
            get {
                if(!cloak){
                    cloak=new Material(Resources.Load<Shader>("EvadeEcho"));
                    cloak.SetFloat("_Fade",.38f);
                    cloak.SetFloat("_Cloak",1);
                }
                return cloak;
            }
        }
        Mesh quad;
        float echoLife,shockLife;
        Matrix4x4[] poses;
        Matrix4x4 shockPose;

        void Fragments(Vector3 p){
            for(int i=0;i<8;i++){
                var v=Random.onUnitSphere;
                v.y=Abs(v.y)+.36f;
                var f=Spawn(rod,p,Random.rotation,new Vector3(.15f,.07f,.24f),Vector3.zero,
                    i%3==0?Cyan:new Color32(47,65,95,255),.58f,v*Random.Range(2.4f,4.6f));
                f.debris=true;f.spin=540+i*83;
                Ray(p,p+v*.66f,.032f,i%2==0?Cyan:Color.white,.14f);
            }
        }
        // Replace the closed, single-mesh pickup with a moving lid and a floating chip.
        public void OpenCache(Vector3 p){
            var body=new Vector3(1.22f,.62f,.83f);
            Spawn(rod,p+Vector3.up*.32f,Quaternion.identity,body,body*.8f,new Color32(30,60,96,255),.53f,Vector3.zero);
            var lid=new Vector3(1.25f,.21f,.86f);
            Spawn(rod,p+Vector3.up*.65f,Quaternion.identity,lid,lid*.56f,Cyan,.5f,new Vector3(0,1.45f,.86f)).spin=165;
            Spawn(rod,p+Vector3.up*.52f,Quaternion.Euler(0,0,45),Vector3.one*.42f,Vector3.zero,
                new Color(1,.8f,.26f),.92f,Vector3.up*2.7f);
            Burst(p+Vector3.up*.72f,false,Cyan);
        }
        public void Sigil(Vector3 p,float life){
            p.y=.065f;
            Ring(p,1.96f,Cyan,life);
            Ring(p,1.44f,Color.white,life);
            for(int i=0;i<32;i++){
                var rot=Quaternion.Euler(0,i*11.25f,0);
                var pos=p+rot*Vector3.forward*1.55f;
                var size=i%4==0?new Vector3(.18f,.04f,.48f):new Vector3(.093f,.035f,.15f);
                Spawn(rod,pos,rot,size*.24f,size,i%4==0?Color.white:Cyan,life,Vector3.zero);
                if(i%2==0)Spawn(rod,pos,rot,Vector3.one*.12f,Vector3.zero,Cyan,life,Vector3.up*(i%6+5));
            }
        }
        public void Echo(Transform model,Vector3 offset){
            if(skins==null){
                skins=model.GetComponentsInChildren<SkinnedMeshRenderer>();
                ghost=new Material(Resources.Load<Shader>("EvadeEcho"));
                snapshots=new Mesh[skins.Length];poses=new Matrix4x4[skins.Length];
                for(int i=0;i<skins.Length;i++)snapshots[i]=new Mesh{name="Roll silhouette"};
            }
            echoLife=.32f;
            for(int i=0;i<skins.Length;i++){
                skins[i].BakeMesh(snapshots[i]);
                poses[i]=Matrix4x4.Translate(offset)*skins[i].localToWorldMatrix;
            }
        }
        public void Shock(Vector3 p,Transform camera){
            if(!shock){
                shock=new Material(Resources.Load<Shader>("Shockwave"));
                quad=new Mesh{name="Refraction"};
                quad.vertices=new[]{new Vector3(-1,-1),new Vector3(-1,1),new Vector3(1,1),new Vector3(1,-1)};
                quad.triangles=new[]{0,1,2,0,2,3};
            }
            shockPose=Matrix4x4.TRS(p,camera.rotation,Vector3.one*3.75f);
            shockLife=.3f;
        }
        void TickEffects(float dt){
            echoLife=Max(0,echoLife-dt);shockLife=Max(0,shockLife-dt);
        }
        // Draw the same frozen frame while the player has the map open.
        void LateUpdate(){
            if(echoLife>0){
                ghost.SetFloat("_Fade",echoLife/.32f);
                for(int i=0;i<skins.Length;i++)
                    for(int j=0;j<snapshots[i].subMeshCount;j++)
                        Graphics.DrawMesh(snapshots[i],poses[i],ghost,0,null,j,null,false,false);
            }
            if(shockLife>0){
                shock.SetFloat("_Phase",1-shockLife/.3f);
                Graphics.DrawMesh(quad,shockPose,shock,0,null,0,null,false,false);
            }
        }
        void DisposeEffects(){
            if(snapshots!=null)foreach(var mesh in snapshots)Destroy(mesh);
            if(ghost)Destroy(ghost);
            if(cloak)Destroy(cloak);
            if(shock)Destroy(shock);
            if(quad)Destroy(quad);
        }
    }
}
