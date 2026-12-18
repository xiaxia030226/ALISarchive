using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    static class Campus
    {
        const int white=0xf6fcff, ink=0x253d60, steel=0x698bab, pale=0xd5ebfd,
            blue=0x1788d3, sky=0x46c6fa, gold=0xffb637, mint=0x72ffff;
        public static void Make(Material day,Material neon)
        {
            var root=new GameObject("Skyline • campus flight deck").transform;
            var m=new DeckMesh();
            m.Box(0,-.42f,0,34,.7f,17,0x97b0ca);
            int[] tile={0xe9f3ff,0xe6f1ff,0xe4effc,0xedf6ff,0xe8f2ff};
            for(int x=-8;x<8;x++) for(int z=-4;z<4;z++){
                bool border=z==-4||z==3;
                m.Box(2*x+1,-.053f,2*z+1,1.976f,.106f,1.976f,border?0xadc6df:tile[(x*17+z*23+450)%5]);
            }
            m.Bake("Porcelain tiles",day,root,false);
            m=new DeckMesh();
            foreach(int side in new[]{-1,1}){
                m.At(0,0,side==1?0:180);
                m.Box(0,.007f,5.9f,32,.012f,.32f,gold);
                m.Box(0,.007f,5.65f,32,.012f,.055f,white);
                m.Box(0,.007f,6.24f,32,.012f,.075f,white);
                m.Box(15.08f,.009f,0,.2f,.01f,11.3f,gold);
                for(int i=-15;i<=15;i++){
                    m.Box(i,.015f,5.9f,.1f,.006f,.365f,white,32);
                    m.Box(i+.25f,.015f,5.9f,.1f,.006f,.365f,white,32);
                    if(i%2==0)m.Box(i,.01f,5.39f,1.18f,.01f,.045f,white);
                }
                for(int k=-1;k<=1;k++){
                    float x=10*k;
                    m.Box(x,.006f,4.99f,2.8f,.012f,.44f,0x77bce3);
                    for(int j=-2;j<=2;j++) m.Box(x+j*.4f,.014f,4.99f,.2f,.006f,.36f,white,32);
                }
                for(int k=0;k<3;k++) for(int j=-1;j<=1;j+=2)
                    m.Box(10+k*.57f,.013f,.39f*j,.21f,.008f,1.0f,0x9ec8e7,-36*j);
                m.Box(5.7f,.007f,0,5.3f,.01f,.04f,white);
                for(int i=0;i<4;i++)m.Box(2.6f+i*1.7f,.009f,0,.045f,.012f,.39f,white);
            }
            m.At(0,0);
            m.Ring(0,.012f,0,2.47f,2.4f,0xa0cce8,96);
            for(int i=0;i<4;i++)m.Ring(0,.014f,0,2.34f,2.3f,0x9fcae5,20,67,90*i+11);
            // Split wing crest on the landing pad.
            for(int i=0;i<2;i++){
                m.At(0,0,i*180);
                m.Box(0,.012f,1.33f,2.62f,.01f,.11f,blue);
                m.Box(1.32f,.012f,0,.11f,.01f,2.74f,blue);
            }
            m.At(0,0);
            for(int i=-1;i<=1;i++)m.Box(i*.57f,.013f,.16f,.32f,.01f,1.63f,blue,32);
            m.Box(0,.013f,-.93f,1.95f,.01f,.09f,blue);
            m.Bake("Flight markings",day,root,false);

            var lights=new DeckMesh();
            m=new DeckMesh();
            for(int side=0;side<2;side++){
                m.At(0,0,side*180);lights.At(0,0,side*180);
                m.Box(0,.05f,7.63f,33,.28f,.48f,ink);
                for(int i=0;i<16;i++){
                    float x=2*i-15;
                    m.Box(x,.58f,7.66f,1.95f,.73f,.13f,0x6fb9e9);
                    m.Box(x,.57f,7.57f,1.96f,.045f,.035f,0xbde7ff);
                    m.Box(x-1,.65f,7.63f,.115f,1.3f,.17f,steel);
                    m.Box(x,1.19f,7.63f,2,.1f,.105f,white);
                    if(i%3!=1)continue;
                    m.Box(x,.62f,7.32f,3.68f,1.24f,.45f,ink);
                    m.Box(x,.62f,7.07f,3.47f,1.04f,.07f,blue);
                    m.Box(x,.55f,7.02f,3.26f,.62f,.04f,0x1067a9);
                    lights.Box(x,1.04f,7,3.29f,.085f,.06f,mint);
                    for(int k=-1;k<=1;k++){
                        lights.Box(x+k*.37f,.56f,6.985f,.19f,.4f,.04f,mint,0,0,-27);
                        m.Box(x+k*.28f,.17f,6.99f,.18f,.036f,.03f,white);
                    }
                    for(int j=-1;j<=1;j+=2){
                        m.Box(x+j*1.65f,.36f,7,.31f,.72f,.36f,steel);
                        m.Box(x+j*1.65f,.13f,6.93f,.41f,.25f,.6f,ink);
                        m.Box(x+j*1.14f,.55f,6.99f,.52f,.04f,.02f,white);
                    }
                }
                m.Box(16,.4f,0,.58f,.84f,15,steel);
                m.Box(16,.85f,0,.6f,.09f,15,white);
                for(int i=0;i<6;i++){
                    float z=i*2.5f-6.25f;
                    m.Box(15.65f,.63f,z,.18f,1.35f,.16f,ink);
                    lights.Box(15.65f,1.3f,z,.22f,.11f,.2f,mint);
                }
                for(int j=-2;j<=2;j++){
                    if(side==1)continue;
                    float x=j*7+1;
                    for(int k=0;k<(j==0?1:2);k++){
                        float y=k*.54f;
                        m.Box(x,y+.28f,6.57f,1.01f,.52f,.71f,blue);
                        m.Box(x,y+.48f,6.57f,1.08f,.105f,.78f,sky);
                        m.Box(x,y+.25f,6.19f,.46f,.12f,.055f,white);
                        for(int t=-1;t<=1;t+=2)m.Box(x+t*.39f,y+.27f,6.18f,.063f,.49f,.05f,ink);
                    }
                }
                for(int j=-2;j<=2;j++){
                    float x=j*6.2f-1.15f;
                    m.Box(x,.09f,5.96f,1.45f,.18f,.57f,steel);
                    m.Box(x,.29f,5.96f,1.35f,.38f,.28f,gold);
                    for(int k=-2;k<=2;k++)m.Box(x+k*.25f,.29f,5.96f,.12f,.39f,.29f,ink,0,0,-22);
                }
            }
            m.Bake("Safety rails and equipment",day,root);
            lights.Bake("Signal strips",neon,root,false);
            Buildings(root,day);
        }
        static void Buildings(Transform root,Material day)
        {
            var m=new DeckMesh();
            var random=new System.Random(363);
            float Rand(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
            for(int j=0;j<2;j++){
                m.At(0,0,j*180);
                m.Box(0,-.85f,10,46,.6f,5,0xc2ddf6);
                if(j==1){
                    m.Box(0,-.5f,9.7f,36,.64f,2.3f,steel);
                    for(int i=-8;i<=8;i++){
                        m.Box(i*2,-.14f,9.6f,1.93f,.1f,1.9f,pale);
                        for(int k=-3;k<=3;k++)m.Box(i*2+k*.19f,-.07f,9.6f,.11f,.06f,1.29f,steel);
                    }
                }else{
                for(int i=-5;i<=5;i++){
                    float x=i*4;
                    m.Box(x,2,13,3.97f,8,2,white);
                    m.Box(x,1.6f,11.82f,4,.36f,.42f,blue);
                    m.Box(x,.45f,11.92f,3.89f,1.91f,.25f,pale);
                    for(int k=0;k<3;k++){
                        m.Box(x,2.98f+2.4f*k,11.95f,3.76f,1.88f,.25f,0x79bde5);
                        m.Box(x,3.68f+2.4f*k,11.75f,3.87f,.3f,.25f,0x3b86b9);
                        m.Box(x,4.1f+2.4f*k,11.7f,4,.45f,.65f,white);
                        for(int n=-1;n<=1;n++)m.Box(x+n,2.99f+2.4f*k,11.76f,.08f,1.98f,.2f,white);
                    }
                    m.Box(x-2,3.35f,11.66f,.27f,8.4f,.85f,pale);
                    if(i%2==0){
                        m.Box(x,1.18f,11.54f,1.06f,3.45f,.12f,blue);
                        m.Box(x,2.7f,11.46f,1.1f,.13f,.13f,gold);
                        for(int k=-1;k<=1;k++)m.Box(x+k*.238f,1.68f,11.45f,.127f,.47f,.05f,white,0,0,-27);
                        m.Box(x,.94f,11.45f,.73f,.057f,.06f,white);
                    }else{
                        m.Box(x,.76f,11.64f,2.27f,2.5f,.33f,ink);
                        for(int n=-1;n<=1;n+=2)m.Box(x+n*.52f,.8f,11.43f,1,2.2f,.11f,0x598dbf);
                        m.Box(x,2,11.25f,2.6f,.16f,1.37f,white);
                    }
                }
                for(int i=-4;i<=4;i++){
                    float x=i*5.3f+1.7f;
                    m.Box(x,-.24f,9.64f,3.3f,.68f,1.62f,white);
                    m.Box(x,.12f,9.64f,3.1f,.1f,1.44f,0x59bd95);
                    m.Box(x,.75f,9.64f,.22f,1.6f,.22f,0x97726b);
                    for(int n=0;n<8;n++){
                        float y=Rand(1.3f,2.6f);
                        m.Orb(x+Rand(-.65f,.65f),y,9.64f+Rand(-.48f,.48f),.84f,.92f,.8f,
                            y>2.1f?0xb7eb75:y>1.62f?0x7fd975:0x45ba88);
                    }
                    for(int n=0;n<9;n++)m.Orb(x+Rand(-1.42f,1.42f),.24f,9.22f,.32f,.29f,.38f,n%3==0?0xbced7a:0x6fda89,6);
                }
                }
                for(int i=-5;i<=5;i++){
                    float z=i*4;
                    m.Box(22,-3,z,7,5.8f,4,0xc0dff8);
                    m.Box(20,.08f,z,3,.36f,4,white);
                    m.Box(20,.37f,z,2.4f,.27f,3.8f,0x78b7da);
                    m.Orb(20,1,z,1.4f,1.6f,1.7f,0x87d991);
                }
            }
            m.Bake("Academy promenade",day,root,false);
        }

        public static GameObject Drone(Material day,bool heavy)
        {
            var m=new DeckMesh();
            int accent=heavy?0xff9f22:0xff4262;
            m.Orb(0,0,0,.51f,.38f,.43f,ink,12);
            m.Orb(0,.135f,-.05f,.5f,.34f,.415f,white,12);
            m.Box(0,.445f,-.04f,.22f,.08f,.39f,ink);
            m.Box(0,.485f,-.04f,.105f,.045f,.255f,accent);
            m.Box(0,.1f,-.436f,.32f,.124f,.085f,ink);
            m.Box(0,.1f,-.488f,.2f,.043f,.035f,accent);
            m.Box(0,.015f,.38f,.62f,.22f,.15f,0x15203f);
            m.Box(0,.025f,.466f,.43f,.09f,.036f,accent);
            m.Box(0,.03f,.49f,.15f,.06f,.027f,0xffecd6);
            for(int j=-1;j<=1;j+=2){
                m.Box(.54f*j,.02f,0,.27f,.17f,.27f,ink);
                m.Box(.72f*j,.1f,-.08f,.28f,.56f,.59f,accent,0,0,-23*j);
                m.Box(.81f*j,.32f,-.08f,.31f,.12f,.68f,white,0,0,-23*j);
                m.Box(.68f*j,-.19f,-.07f,.24f,.14f,.43f,ink,0,0,-23*j);
                m.Box(.65f*j,-.28f,-.07f,.185f,.09f,.34f,mint,0,0,-23*j);
                m.Box(.83f*j,.385f,-.08f,.25f,.05f,.49f,ink,0,0,-23*j);
                for(int k=-1;k<=1;k++)
                    m.Box(.85f*j,.419f,-.08f+k*.127f,.17f,.032f,.051f,steel,0,0,-23*j);
                m.Box(.85f*j,.058f,-.08f,.054f,.18f,.42f,ink,0,0,-23*j);
                m.Box(.878f*j,.054f,-.08f,.06f,.064f,.24f,mint,0,0,-23*j);
                if(heavy){
                    m.Box(.4f*j,-.19f,.28f,.26f,.24f,.79f,steel);
                    m.Box(.4f*j,-.19f,.62f,.31f,.285f,.21f,ink);
                    m.Box(.4f*j,-.19f,.734f,.16f,.14f,.025f,accent);
                }
            }
            return m.Bake(heavy?"Amber guard":"Coral scout",day);
        }
    }
}