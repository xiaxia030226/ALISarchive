using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    // 根据房间制作地面、装饰、护栏与障碍等外观。
    public static partial class ChapterBuilder
    {
        static void Prop(string name,float x,float z,float w=0,float d=0){
            ChapterArt.Place(room.transform,name,x,z);
            if(w>0)room.walls.Add(new Rect(x-w/2,z-d/2,w,d));
        }
        static void Tree(float x,float z,bool sakura){
            m.Box(x,.78f,z,.24f,1.56f,.25f,0x986659);
            for(int i=0;i<5;i++){
                float a=i*PI*.4f;
                m.Orb(x+.62f*Cos(a),1.91f+.21f*Sin(i*15),z+.61f*Sin(a),.98f,.91f,.98f,
                    sakura?(i%2==0?0xffbad5:0xfa93be):i%2==0?0x58ca94:0xaadd71);
            }
            m.Orb(x,2.57f,z,1.15f,.85f,1.12f,sakura?0xffd4e7:0xc1ed78);
        }
        static void Planter(float x,float z,bool cherry)=>Prop(cherry?"Cherry":"Garden",x,z,2.75f,1.27f);
        static void Rail(float x,float z,float length,float yaw=0){
            m.At(x,z,yaw);
            m.Box(0,.1f,0,length,.23f,.24f,steel);
            m.Box(0,.91f,0,length,.09f,.16f,white);
            m.Box(0,.56f,0,length,.05f,.06f,0x73c5e6);
            int count=CeilToInt(length/2);
            for(int i=0;i<=count;i++)m.Box((i/(float)count-.5f)*length,.51f,0,.11f,1,.15f,ink);
            m.At(0,0);
        }
        static void Crate(float x,float z)=>Prop("Freight",x,z,1.9f,1.32f);
        static void MakeArea(){
            var root=room.transform;
            bool interior=id==0||id==3||id==5;
            bool dark=id==3||id==6||id==Sector.Trial;
            m=new DeckMesh();
            m.Box(0,-.47f,0,25,.77f,13,steel);
            if(room.Annex)m.Box(0,-.47f,8,5,.77f,4,steel);
            for(int x=-6;x<6;x++)for(int z=-3;z<3;z++){
                int tile=dark?((x+z)%2==0?0x617796:0x607493):
                    id==0?((x+z)%2==0?0xffe5bb:0xffedc8):
                    (x+z)%2==0?0xddeafa:0xeaf4ff;
                m.Box(x*2+1,-.061f,z*2+1,1.974f,.12f,1.974f,tile);
            }
            if(room.Annex){
                for(int k=-2;k<=2;k++)m.Box(k,-.06f,8,.98f,.12f,4,white);
                Rail(0,10,5);Rail(-2.48f,8,4,90);Rail(2.48f,8,4,90);
            }
            for(int s=-1;s<=1;s+=2){
                m.Box(0,.012f,s*5.66f,23.91f,.02f,.21f,accent);
                m.Box(0,.012f,s*5.43f,23.91f,.02f,.05f,white);
                for(int k=-11;k<=11;k++)m.Box(k,.026f,s*5.66f,.095f,.012f,.24f,white,28);
                m.Box(11.7f*s,.01f,0,.18f,.02f,11.34f,accent);
                for(int t=-1;t<=1;t+=2)Rail(s*12,t*3.75f,4.5f,90);
                if(room.Annex)Rail(7.25f*s,6,9.5f);
            }
            Rail(0,-6,24);
            if(!room.Annex)Rail(0,6,24);
            if(id==6||id==5||id==7||id==Sector.Trial){
                for(int j=0;j<4;j++){
                    m.Ring(0,.02f,0,4.41f,4.26f,accent,21,78,6+j*90);
                    m.Ring(0,.023f,0,4.16f,4.09f,white,21,78,6+j*90);
                }
                m.Ring(0,.016f,0,2.8f,2.71f,accent,72);
                for(int j=0;j<32;j++){
                    m.At(0,0,j*11.25f);m.Box(0,.025f,3.9f,.075f,.013f,.2f,white);
                }
                m.At(0,0);
            }
            if(id==6){
                for(int k=-1;k<=1;k+=2){
                    for(int j=0;j<4;j++)m.Box(k*7,.019f,j*.48f-.72f,2,.02f,.21f,gold,24);
                }
            }
            if(id==Sector.Trial){
                for(int s=-1;s<=1;s+=2){
                    for(int n=0;n<8;n++){
                        m.Box(s*(5.6f+n*.6f),.024f,0,.28f,.02f,1.2f,n<4?white:accent,24);
                        m.Box(s*(5.6f+n*.6f),.024f,4.9f*s,.18f,.02f,.48f,accent);
                    }
                    for(int k=-1;k<=1;k+=2){
                        m.Ring(7*s,.026f,3.3f*k,1.25f,1.15f,accent,32);
                        m.Ring(7*s,.027f,3.3f*k,1.02f,.98f,white,32);
                    }
                }
            }
            if(id==4){
                for(int j=-1;j<=1;j+=2){
                    m.Box(0,.017f,j*3.27f,23.1f,.02f,.13f,blue);
                    for(int k=-10;k<=10;k+=2)m.Box(k,.02f,j*2.96f,1,.02f,.09f,white);
                    for(int t=-1;t<=1;t+=2){
                        m.Box(j*3.1f,.18f,t*3.21f,.71f,.36f,.39f,ink);
                        m.Box(j*3.1f,.42f,t*3.21f,.39f,.15f,.35f,pink);
                    }
                }
            }
            Bake(Sector.Scenes[id]+" Floor",root,false,false);
            m=new DeckMesh();
            if(interior){
                float back=room.Annex?10.6f:6.6f;
                m.Box(0,2.3f,back,37,6.3f,.86f,dark?ink:white);
                for(int i=-5;i<=5;i++){
                    float x=i*3;
                    m.Box(x,2.1f,back-.46f,2.83f,2.1f,.2f,steel);
                    m.Box(x,2.1f,back-.62f,2.69f,1.98f,.15f,dark?0x395a85:0x76bef1);
                    m.Box(x,2.83f,back-.72f,2.65f,.41f,.06f,dark?0x638fb7:0xaee9ff);
                    m.Box(x,2.15f,back-.77f,.12f,2.05f,.11f,white);
                    m.Box(x,.54f,back-.53f,3,.22f,.24f,accent);
                    m.Box(x,3.37f,back-.65f,3,.19f,.64f,accent);
                }
            }
            if(id==0){
                m.Box(0,.023f,0,6.8f,.024f,4.5f,0x419ccc);
                m.Box(0,.038f,0,6.49f,.008f,4.22f,0x63d2d5);
                for(int i=-1;i<=1;i++)m.Box(i*.69f,.048f,0,.36f,.011f,1.73f,white,33);
                for(int i=0;i<3;i++)Prop(i==1?"Candy":"Arcade",-6+i*1.45f,4.51f,1.2f,1.18f);
                for(int k=-1;k<=1;k+=2)Prop("Desk",5*k,-3.88f,4,1.49f);
                Prop("Lounge",3.3f,4.2f,4,1.35f);
                Planter(8.5f,4.4f,false);
            }
            if(id==1){
                for(int s=-1;s<=1;s+=2){
                    Planter(s*6,4.6f,true);Crate(s*6,-3.4f);
                    for(int i=0;i<30;i++)m.Box(s*(5+Sin(i*25)*2),.034f,2.8f+Cos(i*13)*2,.118f,.012f,.065f,pink,i*31);
                }
            }
            if(id==3){
                for(int s=-1;s<=1;s+=2)for(int j=-1;j<=1;j+=2){
                    Crate(5*s,3*j);Crate(7*s,3*j);
                    Prop("Shelf",s*6,3*j);
                }
            }
            if(id==5){
                for(int i=0;i<4;i++)Prop("Service",i*3-4,4.6f,2.1f,1.43f);
                Planter(-6,-3.95f,false);
            }
            if(id==7){
                Prop("Spring",0,1,3.9f,3.9f);
                for(int j=-1;j<=1;j+=2){Planter(6*j,4.6f,true);Planter(6*j,-4.5f,true);}
            }
            if(interior||id==1)Bake(Sector.Scenes[id]+" Furnishing",root);
            m=new DeckMesh();
            if(id==4||id==1){
                for(int s=-1;s<=1;s+=2)for(int k=0;k<2;k++)
                    Prop("Tower",s*(3.86f+k*6.42f),6.86f);
            }
            if(id==6){
                for(int k=-4;k<=4;k++)Prop("Server",k*3,8.34f);
                Prop("Reactor",0,7.33f);
            }
            for(int k=-6;k<=6;k++)for(int s=-1;s<=1;s+=2){
                float z=s*(13+Abs(k%3)*1.6f);
                float top=(s>0&&!interior?1.1f:-3.5f)+2.2f*Sin(57*k);
                m.Box(k*3.75f,top-5,z,3.63f,10,3.3f,0x9bd1ef);
                m.Box(k*3.75f,top,z,3.76f,.34f,3.5f,white);
                for(int j=1;j<=5;j++)m.Box(k*3.75f,top-j*1.54f,z-1.66f,3.54f,.7f,.1f,0x7ab1dc);
                if(k%2==0)m.Box(k*3.75f,top+.65f,z,1.94f,1.15f,1.9f,0xb7d8ee);
                m.Box(s*17,-2.03f,k*3,5,.38f,3,0xc0d7ea);
                m.Box(s*17,-1.83f,k*3,3.8f,.26f,2.77f,0x84cee8);
                if(k%2==0&&id!=4)Tree(s*17,k*3,id==1||id==7);
            }
            Bake(Sector.Scenes[id]+" Skyline",root,false,false);
        }
    }
}
