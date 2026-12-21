using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    public static partial class ChapterBuilder
    {
        static void Block(float x,float z,float w,float d,float h,int color){
            m.Box(x,h/2,z,w,h,d,color);
            room.walls.Add(new Rect(x-w/2,z-d/2,w,d));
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
        static void Planter(float x,float z,bool cherry){
            Block(x,z,2.75f,1.27f,.53f,white);
            m.Box(x,.54f,z,2.6f,.08f,1.13f,0x51b78a);
            for(int i=-3;i<=3;i++)m.Orb(x+i*.35f,.64f,z-.32f,.34f,.3f,.36f,i%2==0?0x87db82:0x60cd99,6);
            Tree(x,z,cherry);
        }
        static void Rail(float x,float z,float length,float yaw=0){
            m.At(x,z,yaw);
            m.Box(0,.1f,0,length,.23f,.24f,steel);
            m.Box(0,.91f,0,length,.09f,.16f,white);
            m.Box(0,.56f,0,length,.05f,.06f,0x73c5e6);
            int count=CeilToInt(length/2);
            for(int i=0;i<=count;i++)m.Box((i/(float)count-.5f)*length,.51f,0,.11f,1,.15f,ink);
            m.At(0,0);
        }
        static void Crate(float x,float z){
            Block(x,z,1.9f,1.32f,1.08f,ink);
            m.Box(x,1.1f,z,1.94f,.17f,1.36f,accent);
            m.Box(x,.57f,z-.679f,1.66f,.75f,.04f,steel);
            for(int i=-1;i<=1;i+=2)m.Box(x+i*.64f,.64f,z,.14f,1.26f,1.4f,white);
            m.Box(x,.63f,z-.73f,.68f,.16f,.04f,gold);
        }
        static void Cabinet(float x,float z){
            Block(x,z,1.2f,1.18f,1.18f,ink);
            m.Box(x,1.89f,z+.18f,1.2f,1.44f,.8f,accent);
            m.Box(x,1.87f,z-.275f,1.04f,.97f,.16f,ink,0,-9);
            m.Box(x,1.88f,z-.37f,.91f,.81f,.07f,0x5fd7f0,0,-9);
            for(int k=-1;k<=1;k++)m.Box(x+k*.22f,1.88f,z-.43f,.13f,.42f,.07f,white,0,-9,-32);
            m.Box(x,1.16f,z-.48f,1.23f,.16f,.53f,white);
            m.Box(x,2.57f,z-.07f,1.23f,.34f,.91f,ink);
            m.Box(x,2.56f,z-.54f,.92f,.16f,.03f,gold);
            m.Box(x-.32f,1.38f,z-.53f,.06f,.27f,.06f,ink);
            m.Orb(x-.32f,1.54f,z-.53f,.11f,.11f,.11f,pink);
            m.Orb(x+.25f,1.27f,z-.51f,.12f,.08f,.12f,blue);
        }
        static void MakeArea(){
            var root=room.transform;
            bool interior=id==0||id==3||id==5;
            bool dark=id==3||id==6;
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
            if(id==6||id==5||id==7){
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
                for(int i=0;i<3;i++)Cabinet(-6+i*1.45f,4.51f);
                for(int k=-1;k<=1;k+=2){
                    float x=k*5;
                    Block(x,-3.88f,4,1.49f,.89f,0xc7825c);
                    m.Box(x,.94f,-3.88f,4.11f,.15f,1.55f,0xfbd293);
                    for(int j=-1;j<=1;j+=2){
                        m.Box(x+j*.95f,1.47f,-4.26f,1.27f,.82f,.13f,ink);
                        m.Box(x+j*.95f,1.47f,-4.34f,1.1f,.66f,.03f,blue);
                        m.Box(x+j*.95f,1.12f,-4.25f,.12f,.4f,.16f,steel);
                        m.Box(x+j*.95f,1.04f,-3.68f,.96f,.07f,.31f,ink);
                    }
                }
                Block(3.3f,4.2f,4,1.35f,.67f,0x357bc3);
                m.Box(3.3f,1,4.75f,4,.98f,.39f,0x357bc3);
                for(int i=0;i<3;i++)m.Box(2+i*1.3f,.71f,4,1.25f,.24f,1.04f,0x71bcf6);
                m.Box(2,.99f,4.2f,.75f,.67f,.32f,gold,0,0,13);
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
                    for(int k=-1;k<=1;k+=2)m.Box(s*6+k*2,1.08f,3*j,.13f,2.16f,.17f,gold);
                    m.Box(s*6,1.57f,3*j,4.22f,.16f,1.41f,steel);
                    m.Box(s*6,1.95f,3*j,2.61f,.68f,1.21f,0xb7804b);
                }
            }
            if(id==5){
                for(int i=0;i<4;i++){
                    float x=i*3-4;
                    Block(x,4.6f,2.1f,1.43f,1.66f,white);
                    m.Box(x,.99f,3.83f,1.73f,1,.14f,ink);
                    m.Box(x,.99f,3.73f,.67f,.17f,.05f,cyan);
                    m.Box(x,.99f,3.73f,.17f,.67f,.05f,cyan);
                    m.Box(x,1.72f,4.6f,2.19f,.16f,1.46f,accent);
                }
                Planter(-6,-3.95f,false);
            }
            if(id==7){
                Block(0,1,3.9f,3.9f,.39f,white);
                m.Box(0,.41f,1,3.7f,.1f,3.7f,cyan);
                m.Orb(0,.45f,1,1.02f,.36f,1.02f,blue);
                m.Box(0,1.1f,1,.28f,1.62f,.28f,white);
                m.Orb(0,1.9f,1,.83f,.21f,.83f,white);
                m.Orb(0,2.32f,1,.43f,.46f,.43f,gold);
                for(int i=0;i<10;i++)m.Box(.61f*Cos(i*.63f),1.22f,1+.61f*Sin(i*.63f),.064f,1.37f,.06f,cyan);
                for(int j=-1;j<=1;j+=2){Planter(6*j,4.6f,true);Planter(6*j,-4.5f,true);}
            }
            Bake(Sector.Scenes[id]+" Furnishing",root);
            m=new DeckMesh();
            if(id==6){
                for(int k=-4;k<=4;k++){
                    m.Box(k*3,1.6f,7.75f,2.9f,4.9f,1.7f,ink);
                    m.Box(k*3,1.6f,6.85f,2.5f,2.01f,.19f,0x465579);
                    for(int j=-1;j<=1;j++)m.Box(k*3+j*.53f,1.72f,6.73f,.27f,1.04f,.08f,accent,0,0,-25);
                    m.Box(k*3,.39f,6.72f,2.75f,.11f,.14f,gold);
                }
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