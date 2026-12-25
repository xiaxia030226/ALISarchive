using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
namespace SkyDeck {
public static class SingleMapArt {
 const string Art="Assets/Demos/ALISGame/Art/SingleMap/", Path="Assets/Demos/ALISGame/Art/Resources/ALISGame/SingleMap/";
 const int W=0xf5faff,N=0x243854,B=0x407edd,S=0x95b7d6,C=0x36f4ff,Y=0xffc541,D=0x12203b,M=0x29b99d;
 static DeckMesh m;
 static GameObject root;
 static Material day,light,fade;
 static void Box(float x,float y,float z,float w,float h,float d,int c,float roll=0)=>m.Box(x,y,z,w,h,d,c,0,0,roll);
 static void Start(string name){root=new GameObject(name);m=new DeckMesh();}
 static GameObject Part(string name,Material mat=null){
 var o=m.Bake(root.name+"_"+name,mat?mat:day,root.transform,!mat,Art);
 o.name=name;m=new DeckMesh();return o;
 }
 static void End(){
 if(!PrefabUtility.SaveAsPrefabAsset(root,Path+root.name+".prefab"))throw new System.Exception(root.name);
 Object.DestroyImmediate(root);
 }
 static Material Coat(string name,string shader,int mode=-1){
 var path=Art+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
 var sh=AssetDatabase.LoadAssetAtPath<Shader>(Art+shader+".shader");
 if(!mat){mat=new Material(sh);AssetDatabase.CreateAsset(mat,path);}
 if(mode>=0)mat.SetFloat("_Mode",mode);
 EditorUtility.SetDirty(mat);return mat;
 }
 static void Case(float x,float y,float z,float w,float h,float d,int color){
 m.Housing(x,y,z,w,h,d,color,.09f);
 foreach(int sign in new[]{-1,1}){
 Box(x+sign*w*.34f,y,z,.085f,h+.025f,d+.025f,N);
 Box(x+sign*w*.34f,y+h*.32f,z-d*.52f,.12f,.11f,.04f,Y);}
 Box(x,y,z-d*.51f,w*.38f,h*.25f,.04f,N);
 Box(x,y,z-d*.51f-.024f,w*.22f,.05f,.02f,C);
 }
 static void Contact(float w,float d){
 for(int k=3;k>=1;k--)
 Box(.043f*k,.014f-.003f*k,.032f*k,w+k*.14f,.004f,d+k*.11f,k==3?0xbdd3ec:k==2?0x9ebadb:0x7e9fc3);
 }
 static void House(bool depot){
 Start(depot?"Warehouse":"Club");
 Contact(8,6);
 int trim=depot?Y:B;
 for(int i=-1;i<=1;i+=2){
 Box(i*3.89f,1.51f,0,.22f,3,6,W);
 Box(i*2.59f,.18f,-2.9f,2.8f,.36f,.2f,N);
 Box(i*3.84f,.21f,0,.34f,.42f,6,N);
 for(int j=-2;j<=2;j++){
 Box(i*3.75f,1.78f,j,.06f,1.45f,.89f,0x6facdb);
 Box(i*3.71f,1.78f,j,.04f,.055f,.89f,W);}
 }
 Box(0,1.5f,2.91f,8,3,.18f,W);
 Box(0,.29f,2.78f,8,.58f,.12f,N);
 for(int i=-3;i<=3;i++){
 Box(i,1.8f,2.79f,.93f,1.4f,.07f,0x70bde4);
 Box(i,2.27f,2.73f,.93f,.05f,.05f,W);
 Box(i,.04f,0,.024f,.01f,5.8f,S);}
 Box(0,.023f,0,7.7f,.03f,5.8f,0xdce8f1);
 for(int j=-2;j<=2;j++)Box(0,.04f,j,7.7f,.01f,.024f,S);
 Part("Base");
 for(int i=-1;i<=1;i+=2){
 Box(i*2.6f,1.65f,-2.9f,2.8f,2.62f,.2f,W);
 Box(i*1.27f,1.54f,-3,.14f,3,.16f,N);
 Box(i*1.27f,1.65f,-3.09f,.08f,1.3f,.03f,C);
 for(int j=0;j<3;j++){
 Box(i*(1.85f+j*.76f),1.62f,-3.03f,.7f,1.36f,.08f,0x568ccb);
 Box(i*(1.85f+j*.76f),2.05f,-3.08f,.69f,.35f,.024f,0xa3def4);}
 }
 Box(0,2.7f,-3,8,.46f,.19f,trim);
 Box(0,2.52f,-3.21f,3.22f,.14f,.81f,N);
 for(int i=-1;i<=1;i++)Box(.32f*i,2.76f,-3.12f,.15f,.27f,.06f,W,-23);
 Part("FrontWall",fade);
 ChapterArt.Place(root.transform,depot?"Shelf":"Desk",-1.42f,2.17f,0,.045f);
 ChapterArt.Place(root.transform,depot?"Freight":"Arcade",2.51f,2.14f,0,.045f);
 m.Housing(0,3.08f,0,8.32f,.19f,6.28f,N,.22f);
 m.Housing(0,3.24f,0,8.24f,.19f,6.22f,W,.21f);
 for(int i=-4;i<=4;i++)Box(i*.84f,3.36f,0,.06f,.06f,5.95f,S);
 for(int k=0;k<2;k++){
 float x=-2.8f+k*1.42f;
 m.Housing(x,3.6f,1.79f,1.32f,.52f,1.49f,S,.13f);
 m.Ring(x,3.87f,1.79f,.54f,0,N);
 for(int j=0;j<6;j++)m.Box(x,3.89f,1.79f,.055f,.02f,1,S,j*30);}
 m.Ring(1.65f,3.41f,-.5f,1.56f,1.49f,trim);
 if(!depot){Box(1.08f,3.43f,-.5f,.91f,.04f,.29f,B);Box(1.08f,3.43f,-.5f,.29f,.04f,.91f,B);m.Ring(2.14f,3.43f,-.74f,.22f,0,C);m.Ring(2.57f,3.43f,-.26f,.22f,0,Y);}
 else for(int i=-1;i<=1;i++)m.Box(1.65f+i*.54f,3.42f,-.5f,.32f,.03f,1.41f,trim,22);
 Part("Roof",fade);End();
 }
 static void Infrastructure(string name){
 Start(name);
 bool cable=name=="Cable",gate=name=="Gate",ramp=name=="Ramp";
 if(cable){Box(0,.031f,0,.33f,.052f,1,N);Box(0,.059f,0,.2f,.012f,1,Y);}
 else if(gate){
 foreach(int i in new[]{-1,1}){
 m.Housing(1.85f*i,1.62f,0,.7f,3.24f,.8f,W,.13f);
 Box(i*1.85f,.47f,0,.78f,.94f,.91f,N);}
 Box(0,3.18f,0,4.56f,.49f,.88f,B);}
 else if(ramp){
 Box(0,-.025f,0,4,.084f,6,S);
 for(int j=-5;j<=5;j++)Box(0,.024f,j*.5f,4,.012f,.04f,W);
 foreach(int i in new[]{-1,1})m.Box(i*1.94f,.36f,0,.11f,.23f,6.08f,N,0,-4);}
 else {Case(0,.75f,0,1.6f,1.5f,1,N);Box(0,1.05f,-.54f,.82f,.63f,.11f,D);}
 Part("Base");
 foreach(bool on in new[]{true,false}){
 int col=on?C:Y;
 if(cable)Box(0,.07f,0,.085f,.012f,.63f,col);
 else if(gate){
 Box(0,3.445f,0,4.12f,.035f,.52f,on?C:0xff484f);
 for(int i=-3;i<=3;i++)m.Box(i*.51f,3.47f,0,.16f,.025f,.43f,W,30);
 foreach(int i in new[]{-1,1})Box(i*1.85f,1.96f,-.42f,.21f,1.6f,.05f,col);
 if(!on)for(int j=1;j<=5;j++)Box(0,.43f*j,0,3,.064f,.07f,0xff646a);}
 else if(ramp){
 foreach(int i in new[]{-1,1})m.Box(i*1.94f,.49f,0,.09f,.02f,6.08f,col,0,-4);
 if(!on)Box(0,.62f,2.9f,4,.16f,.16f,Y);}
 else {Box(-.06f,1.17f,-.61f,.13f,.32f,.05f,col,-29);Box(.06f,.93f,-.61f,.13f,.32f,.05f,col,-29);Box(0,1.05f,-.61f,.32f,.08f,.05f,col);}
 Part(on?"On":"Off",light).SetActive(!on);}
 End();
 }
 static void Landmark(string name){
 Start(name);
 if(name=="Shelf"||name=="Cover")Contact(name=="Shelf"?4:2,1);
 if(name=="Cover")Case(0,.6f,0,2,1.2f,.96f,B);
 if(name=="Shelf"){
 for(int i=0;i<=2;i++){
 Box(0,i*.86f+.09f,0,4,.12f,1,N);
 Box(0,i*.86f+.09f,-.51f,4,.066f,.02f,Y);
 if(i<2)for(int j=-1;j<=1;j++)Case(j*1.27f,i*.86f+.47f,0,1.12f,.64f,.83f,(j+i)%2==0?S:B);}
 foreach(int k in new[]{-1,1})Box(k*1.94f,1,0,.11f,2,1,B);}
 if(name=="BlueTower"){
 m.Band(0,2,6,1.18f,W,8);m.Band(6,1.2f,9,.75f,B,8);
 for(int i=0;i<8;i++){
 m.At(0,0,i*45);
 Box(0,4,1.2f,.65f,8,.28f,N);
 Box(0,6,1.36f,.16f,4,.04f,C);
 Box(0,8.85f,1,.44f,2.2f,.63f,W);}
 m.At(0,0);m.Band(8,1.55f,8.45f,1.55f,N);
 Part("Spire");
 m.Band(8.2f,.63f,10.7f,.47f,0x187fff);
 m.Band(10.7f,.47f,12,0,C);
 m.Ring(0,10,0,2.56f,2.39f,C);
 m.Ring(0,10.3f,0,1.98f,1.91f,W);
 for(int i=0;i<6;i++)m.Ring(0,10,0,2.98f,2.82f,B,10,44,60*i);
 Part("Beacon",light);End();return;}
 if(name=="Plaza"){
 m.Band(0,1.48f,.45f,1.46f,W);
 m.Ring(0,.45f,0,1.47f,1.29f,S);
 m.Ring(0,.39f,0,1.3f,0,0x49cdeb);
 for(int i=0;i<6;i++){
 m.At(0,0,i*60);Box(0,.87f,.52f,.09f,1.05f,.11f,C);
 m.Orb(0,1.49f,.52f,.08f,.13f,.08f,W);}
 m.At(0,0);m.Band(.37f,.41f,1.32f,.22f,N);
 Box(0,1.95f,0,.92f,.92f,.36f,B,45);Box(0,1.95f,-.2f,.6f,.6f,.05f,C,45);}
 if(name=="Bridge"||name=="Repair"||name=="Court"||name=="Challenge"){
 m.Housing(0,.25f,0,.77f,.5f,.76f,N,.1f);Box(0,1.4f,0,.28f,2.4f,.26f,W);
 if(name=="Bridge"){Box(0,2.65f,0,.44f,.9f,.44f,C);Box(0,3.1f,0,.57f,.09f,.57f,N);}
 else{
 m.frame=Quaternion.Euler(90,0,0);m.origin=Vector3.up*2.38f;
 m.Band(-.18f,1,.16f,1,W,8);m.Ring(0,-.18f,0,1,0,name=="Repair"?M:name=="Challenge"?0x8369db:B,8);
 m.Ring(0,-.19f,0,.88f,.84f,W,48);
 if(name=="Court"){m.Ring(0,-.21f,0,.57f,.4f,W);m.Ring(0,-.22f,0,.23f,0,Y);}
 m.At(0,0);
 if(name=="Repair"){Box(0,2.38f,-.22f,.36f,1.22f,.05f,W);Box(0,2.38f,-.23f,1.22f,.36f,.05f,W);}
 if(name=="Challenge")foreach(int k in new[]{-1,1})Box(.22f*k,2.38f,-.24f,.22f,.9f,.04f,Y,32*k);
 }}
 Part("Body");End();}
 static void Gun(string name,float gap){
 Start(name);
 foreach(int k in new[]{-1,1}){
 m.Housing(0,0,-.35f,.129f,.251f,.7f,W,.044f);
 Box(0,0,-.048f,.135f,.258f,.086f,N);
 Box(0,0,-.105f,.132f,.256f,.025f,B);
 Box(k*.063f,0,-.395f,.02f,.135f,.475f,N);
 Box(k*.076f,0,-.395f,.011f,.037f,.34f,C);
 Box(0,.129f,-.37f,.078f,.012f,.45f,N);
 for(int j=0;j<3;j++)Box(0,.139f,-.51f+j*.079f,.057f,.015f,.04f,C);
 Box(-k*.068f,0,-.38f,.022f,.185f,.55f,B);
 Box(-k*.08f,0,-.38f,.006f,.08f,.5f,C);
 Part(k<0?"LeftRail":"RightRail").transform.localPosition=Vector3.right*(k*gap);}
 m.frame=Quaternion.Euler(90,0,0);
 m.Band(-.66f,.09f,-.03f,.088f,C);
 m.Ring(0,-.029f,0,.09f,0,W);
 for(int j=1;j<7;j++)m.Band(-j*.09f,.112f,-j*.09f+.034f,.112f,B);
 Part("Bore",light).SetActive(gap>.11f);
 new GameObject("Muzzle").transform.SetParent(root.transform,false);End();}
 static void Effect(string key,int mode){
 Start(key);
 if(mode<2){
 m.frame=Quaternion.Euler(90,0,0);
 m.Band(0,mode==0?.22f:.5f,.12f,.5f,W,48);
 m.Band(.12f,.5f,.94f,.5f,W,48);
 m.Band(.94f,.5f,1,.36f,W,48);m.Ring(0,1,0,.36f,0,W);
 if(mode==0)m.Band(-.24f,0,0,.22f,W);}
 if(mode==2){
 foreach(int k in new[]{-1,1})Box(k*.49f,.01f,.5f,.012f,.005f,1,C);
 Box(0,.01f,.5f,.023f,.006f,1,W);}
 if(mode==3)for(int i=0;i<16;i++){
 m.frame=Quaternion.Euler(0,(i%3-1)*48,137.5f*i);
 Box(0,.29f,0,.022f,.16f+.062f*(i%5),.018f,i%2==0?B:C);}
 if(mode==4){
 m.frame=Quaternion.Euler(90,0,0);
 for(int i=0;i<6;i++)m.Ring(0,0,0,.5f,.474f,i%2==0?C:W,12,47,i*60);
 m.frame=Quaternion.Euler(48,0,0);
 m.Ring(0,0,0,.32f,.304f,B);}
 Part("Effect",Coat(key,"Ion",mode));End();}
 static void Ground(){
 Start("CampusGround");
 foreach(var center in new[]{new Vector2(-140,0),new Vector2(-112,0),new Vector2(-84,0),new Vector2(-84,-24),new Vector2(-56,-24),new Vector2(-56,0),new Vector2(-28,0),new Vector2(-28,-24),Vector2.zero}){
 m.At(center.x,center.y);
 Box(0,-.86f,0,24,1.55f,16,0x6693b9);
 Box(0,-.19f,0,24.06f,.17f,16.07f,W);
 if(center.x<0 && (center.y==0||center.x==-84)){
 Box(14,-.26f,0,4,.514f,5,S);
 foreach(int side in new[]{-1,1}){
 Box(14,.05f,side*2.53f,4,.18f,.11f,N);
 Box(14,.019f,side*2.22f,4,.02f,.088f,Y);}
 for(int j=0;j<4;j++)Box(12.5f+j,.006f,0,.966f,.016f,4.14f,0xcfdfec);}
 if(center.y<0){
 Box(0,-.26f,12,4,.514f,8,S);
 foreach(int side in new[]{-1,1}){
 Box(side*2.03f,.05f,12,.11f,.18f,8,N);
 Box(side*1.79f,.01f,12,.09f,.012f,8,Y);}
 for(int j=0;j<8;j++)Box(0,.006f,8.5f+j,3.42f,.016f,.963f,0xcfdfec);}
 if(center.x==-84&&center.y==-24){
 m.Ring(0,.021f,0,3.5f,3.43f,W);
 Box(0,.012f,0,16,.014f,.064f,W);
 foreach(int i in new[]{-1,1})Box(i*8,.012f,0,.063f,.017f,11,W);}
 if(center.x==0||center.x==-28&&center.y<0){
 for(int i=0;i<8;i++)m.Ring(0,.031f,0,4.9f,4.76f,B,12,38,45*i);
 m.Ring(0,.021f,0,4.61f,4.56f,S);}
 if(center.y==0)for(int i=-2;i<=2;i++){
 float xx=5*i,h=3+Abs(i*7+center.x)%6;
 m.Housing(xx,-6+h*.5f,15,4.8f,h,4,W,.25f);
 for(int j=0;j<h-1;j++){
 Box(xx,-5.3f+j,12.94f,4.3f,.66f,.14f,0x579dd4);
 for(int k=-2;k<=2;k++)Box(xx+k*.8f,-5.3f+j,12.84f,.064f,.7f,.11f,W);}
 Box(xx,h-6,15,4.9f,.17f,4.18f,B);
 Box(xx-1,h-5.74f,15,1.5f,.42f,1.28f,S);}

 for(int x=-12;x<12;x++)for(int z=-8;z<8;z++){
 int tint=Abs(z+.5f)>6?0x8caecf:(x+z)%2==0?0xe0edf9:0xdce9f6;
 if(center.y<0 && Abs(x)<9 && Abs(z)<6)tint=center.x==-84?0x80cbd3:0xb4c6dc;
 Box(x+.5f,-.038f,z+.5f,.987f,.08f,.987f,tint);}
 for(int i=-1;i<=1;i+=2){
 Box(0,.01f,i*5.84f,22,.012f,.085f,W);
 for(int j=-5;j<=5;j++){
 if(Abs(j)<2)continue;
 Box(j*2,.08f,i*8.15f,2,.22f,.3f,N);
 Box(j*2,.52f,i*8.15f,2,.08f,.11f,S);
 Box(j*2,.8f,i*8.15f,2,.09f,.16f,B);
 Box(j*2-1,.47f,i*8.15f,.13f,.87f,.21f,W);}
 for(int j=-1;j<=1;j+=2){
 ChapterArt.Place(root.transform,i==j?"Cherry":"Garden",center.x+i*8,center.y+j*10.1f,0,-.17f);
 m.Housing(i*8,-.73f,j*10.1f,4,.88f,3.6f,W,.41f);
 m.Housing(i*8,-.27f,j*10.1f,3.76f,.19f,3.3f,0x53b599,.39f);}
 }
 Part("Deck"+(-center.x)+"_"+(-center.y));}
 End();}
 [MenuItem("ALISGame/Art/Rebuild Single Map Kit")]
 public static void Build(){
 day=AssetDatabase.LoadAssetAtPath<Material>("Assets/Demos/ALISGame/Art/SkyDeck/Generated/Ceramic.mat");
 light=AssetDatabase.LoadAssetAtPath<Material>("Assets/Demos/ALISGame/Art/SkyDeck/Generated/Light.mat");
 fade=Coat("Canopy","Canopy");
 try{
 House(false);House(true);
 foreach(string key in new[]{"PowerBox","Cable","Ramp","Gate"})Infrastructure(key);
 foreach(string key in new[]{"BlueTower","Plaza","Cover","Shelf","Court","Challenge","Bridge","Repair"})Landmark(key);
 Gun("RailGun",.10f);Gun("RailReady",.19f);Gun("RailOpen",.30f);
 int j=0;foreach(string key in new[]{"Bolt","Laser","AimLine","Spark","Charge"})Effect(key,j++);
 Ground();
 foreach(var obj in AssetDatabase.FindAssets("t:Mesh t:Material",new[]{Art.TrimEnd('/')}))AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(obj)));
 }finally{if(root)Object.DestroyImmediate(root);}
 }
}
}
