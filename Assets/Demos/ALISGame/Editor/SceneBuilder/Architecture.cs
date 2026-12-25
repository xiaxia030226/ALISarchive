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
        static void SkylineBlock(int k,float top,float z){
            float x=k*3.75f;
            int type=(k+6)%4;
            float width=type==1?3.14f:3.58f;
            float cut=type==2?.51f:.28f;
            float face=z-1.65f;
            m.Housing(x,top-5,z,width,10,3.3f,0x9bd1ef,cut);
            m.Housing(x,top-.17f,z,width+.1f,.19f,3.4f,0x71a7c7,cut);
            m.Housing(x,top,z,width+.19f,.21f,3.51f,white,cut);
            for(int j=1;j<=5;j++){
                float yy=top-j*1.54f;
                m.Box(x,yy,face-.04f,width-2*cut,.89f,.09f,0x7ab1dc);
                m.Box(x,yy+.49f,face-.1f,width-2*cut+.11f,.1f,.24f,0xd8eafe);
                for(int i=-1;i<=1;i++)m.Box(x+i*.62f,yy,face-.09f,.052f,.9f,.045f,0xc1e1f6);
            }
            if(type==0||type==3){
                m.Housing(x-.34f,top+.47f,z+.49f,1.88f,.85f,1.74f,0xb7d8ee,.24f);
                m.Housing(x-.34f,top+.9f,z+.49f,1.98f,.14f,1.84f,white,.24f);
                for(int i=0;i<3;i++)m.Box(x-.35f,top+.31f+i*.15f,z-.41f,1.1f,.064f,.08f,0x84b7dc);
                m.Box(x+.96f,top+.96f,z+.82f,.068f,1.88f,.068f,0x7bacce);
                m.Orb(x+.96f,top+1.92f,z+.82f,.088f,.088f,.088f,0xff9e93,5);
            }else{
                m.Housing(x,top+.14f,z,2.68f,.16f,2.42f,0xb0d6ea,.22f);
                for(int i=-1;i<=1;i++)m.Box(x+i*.7f,top+.32f,z+.45f,.62f,.082f,1.28f,0x78acd5,0,-12);
            }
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
                    m.Box(x,3.61f,back-.55f,2.91f,.24f,.43f,0xd6e5fa);
                    m.Box(x,3.25f,back-.87f,2.32f,.056f,.11f,0xfff2cf);
                    m.Housing(x-1.5f,2.08f,back-.63f,.24f,4.34f,.76f,white,.07f);
                    m.Box(x-1.5f,1.85f,back-1.019f,.135f,2.35f,.054f,steel);
                    m.Housing(x,1.05f,back-.69f,2.88f,.105f,.59f,white,.072f);
                    if(i%3==0){
                        m.Housing(x,3.41f,back-1.01f,1.32f,.42f,.22f,ink,.08f);
                        for(int j=-1;j<=1;j++)m.Box(x+.21f*j,3.41f,back-1.14f,.092f,.24f,.042f,cyan,0,0,-29);
                    }
                }
            }
            if(id==0){
                m.Housing(0,.023f,0,6.8f,.024f,4.5f,0x419ccc,.45f);
                m.Housing(0,.038f,0,6.49f,.008f,4.22f,0x63d2d5,.38f);
                for(int side=-1;side<=1;side+=2){
                    m.Box(0,.044f,side*1.94f,5.43f,.003f,.041f,0xb5f5f0);
                    for(int j=0;j<3;j++)m.Box(side*(2.48f-j*.18f),.044f,side*1.69f,.087f,.003f,.27f,white,26);
                }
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
                SkylineBlock(k,top,z);
                m.Box(s*17,-2.03f,k*3,5,.38f,3,0xc0d7ea);
                m.Box(s*17,-1.83f,k*3,3.8f,.26f,2.77f,0x84cee8);
                if(k%2==0&&id!=4)m.Grove(s*17,-1.72f,k*3,1.24f,id==1||id==7);
            }
            Bake(Sector.Scenes[id]+" Skyline",root,false,false);
        }
    }
}
