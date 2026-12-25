using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    // 构建基础形体，烘焙带顶点颜色的组合网格。
    // Bake the repeated architecture into vertex-coloured meshes, one per section.
    sealed class DeckMesh
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> indices = new List<int>();
        public Vector3 origin;
        public bool roundedEquipment;
        public Quaternion frame=Quaternion.identity;
        public void At(float x,float z,float yaw=0){
            origin=new Vector3(x,0,z);
            frame=Quaternion.Euler(0,yaw,0);
        }
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int rgb)
        {
            int i=verts.Count;
            Color col=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            col=col.linear;
            for(int k=0;k<4;k++) colors.Add(col);
            verts.Add(origin+frame*a);verts.Add(origin+frame*b);
            verts.Add(origin+frame*c);verts.Add(origin+frame*d);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            indices.Add(i);indices.Add(i+2);indices.Add(i+3);
        }
        public void Box(float x,float y,float z,float w,float h,float d,int color,float yaw=0,float tilt=0,float roll=0)
        {
            if(roundedEquipment && Min(w,h,d)>.115f){
                Housing(x,y,z,w,h,d,color,.16f*Min(w,d),Quaternion.Euler(tilt,yaw,roll));
                return;
            }
            var r=Quaternion.Euler(tilt,yaw,roll);
            Vector3 p=new Vector3(x,y,z),u=r*Vector3.right*w*.5f,v=r*Vector3.up*h*.5f,t=r*Vector3.forward*d*.5f;
            Quad(p-u+v-t,p-u+v+t,p+u+v+t,p+u+v-t,color);
            Quad(p-u-v-t,p+u-v-t,p+u-v+t,p-u-v+t,color);
            Quad(p-u-v-t,p-u+v-t,p+u+v-t,p+u-v-t,color);
            Quad(p-u-v+t,p+u-v+t,p+u+v+t,p-u+v+t,color);
            Quad(p-u-v-t,p-u-v+t,p-u+v+t,p-u+v-t,color);
            Quad(p+u-v-t,p+u+v-t,p+u+v+t,p+u-v+t,color);
        }
        // Three quads per cap keep the projection pass compatible with chamfered corners.
        public void Housing(float x,float y,float z,float w,float h,float d,int color,float cut,Quaternion? rotation=null){
            var r=rotation??Quaternion.identity;
            var center=new Vector3(x,y,z);
            float a=w*.5f,b=d*.5f,c=Min(cut,.8f*Min(a,b));
            Vector3 P(float u,float v)=>center+r*new Vector3(u,0,v);
            var p=new[]{P(-a+c,-b),P(-a,-b+c),P(-a,b-c),P(-a+c,b),
                        P(a-c,b),P(a,b-c),P(a,-b+c),P(a-c,-b)};
            Vector3 t=r*Vector3.up*(h*.5f);
            for(int i=0;i<8;i++){
                var q=p[(i+1)%8];
                Quad(p[i]-t,q-t,q+t,p[i]+t,color);
            }
            void Cap(int i,int j,int k,int l){
                Quad(p[i]+t,p[j]+t,p[k]+t,p[l]+t,color);
                Quad(p[l]-t,p[k]-t,p[j]-t,p[i]-t,color);
            }
            Cap(0,1,2,3);Cap(0,3,4,7);Cap(4,5,6,7);
        }

        public void Grove(float x,float y,float z,float scale,bool pink){
            Box(x,y+.75f*scale,z,.19f*scale,1.57f*scale,.19f*scale,0x855e61,0,0,6);
            for(int i=0;i<7;i++){
                float a=i*2.4f+x*.35f,r=i==6 ? 0 : (.94f-.082f*i)*scale;
                float dx=r*Cos(a),dz=r*.72f*Sin(a);
                float rise=scale*(1.52f+.17f*i+.15f*Sin(a*3));
                int tint=pink?(i<3?0xed89ae:i<6?0xffb3ce:0xffd4da):
                              (i<3?0x42af90:i<6?0x80d68d:0xb4e686);
                int first=verts.Count;
                Orb(x+dx,y+rise,z+dz,.76f*scale,.51f*scale,.68f*scale,tint,7);
                if(i<4)Orb(x+1.48f*dx,y+rise-.12f*scale,z+1.42f*dz,.39f*scale,.28f*scale,.4f*scale,tint,5);
                for(int v=first;v<verts.Count;v++){
                    float light=Clamp01(.53f+(verts[v].y-y-rise)/scale);
                    colors[v]*=Color.Lerp(new Color(.61f,.69f,.85f),Color.white,light);
                }
            }
        }
        public void Ring(float x,float y,float z,float outer,float inner,int color,int steps=64,float arc=360,float offset=0)
        {
            var p=new Vector3(x,y,z);
            for(int i=0;i<steps;i++){
                float a=(offset+arc*i/steps)*Deg2Rad,b=(offset+arc*(i+1)/steps)*Deg2Rad;
                Vector3 u=new Vector3(Sin(a),0,Cos(a)),v=new Vector3(Sin(b),0,Cos(b));
                Quad(p+u*outer,p+v*outer,p+v*inner,p+u*inner,color);
            }
        }
        // Two rings of a solid of revolution. Adjacent bands share the same profile.
        public void Band(float y0,float r0,float y1,float r1,int color,int steps=24){
            Vector3 Point(int i,float y,float r){
                float a=2*PI*i/steps;
                return new Vector3(Sin(a)*r,y,Cos(a)*r);
            }
            for(int i=0;i<steps;i++)
                Quad(Point(i,y0,r0),Point(i+1,y0,r0),Point(i+1,y1,r1),Point(i,y1,r1),color);
        }
        public void Orb(float x,float y,float z,float w,float h,float d,int color,int sides=9)
        {
            Vector3 P(int i,int j){
                float a=PI*2*i/sides,b=PI*(j/6f-.5f);
                return new Vector3(x+w*Sin(a)*Cos(b),y+h*Sin(b),z+d*Cos(a)*Cos(b));
            }
            for(int i=0;i<sides;i++) for(int j=0;j<6;j++) Quad(P(i,j),P(i+1,j),P(i+1,j+1),P(i,j+1),color);
        }
        // DeckMesh emits four private vertices per quad. Match the authored
        // swatches in Architecture and Campus, keeping signs and gameplay marks clean.
        public static bool PaintArchitecture(Mesh mesh,string name,bool equipment=false){
            if(!equipment&&!name.EndsWith(" Skyline")&&!name.EndsWith(" Furnishing")&&
               name!="Academy promenade"&&name!="Safety rails and equipment")return false;
            var points=mesh.vertices;
            var palette=mesh.colors;
            var uv=new Vector3[points.Length];
            bool painted=false;
            for(int i=0;i+3<points.Length;i+=4){
                Color32 color=palette[i].gamma;
                int rgb=color.r<<16|color.g<<8|color.b;
                var box=new Bounds(points[i],Vector3.zero);
                for(int j=1;j<4;j++)box.Encapsulate(points[i+j]);
                var size=box.size;
                bool roof=size.y<.001f;
                if(size.x<.4f||(roof?size.z<.4f:size.y<.35f))continue;
                int slot;
                float strength;
                switch(rgb){
                    case 0x233456 when equipment:
                        slot=7;strength=.37f;break;
                    case 0xffb532 when equipment:
                        slot=0;strength=.42f;break;
                    case 0x80a2bd when equipment:
                        slot=10;strength=.33f;break;
                    case 0x76bef1: case 0xaee9ff: case 0x79bde5:
                        slot=8;strength=.48f;break;
                    case 0x395a85: case 0x638fb7: case 0x598dbf:
                        slot=9;strength=.36f;break;
                    case 0x7ab1dc:
                        slot=9;strength=.29f;break;
                    case 0x9bd1ef: case 0xb7d8ee: case 0xf6fcff:
                        slot=10;strength=roof ? .22f : .17f;break;
                    case 0x1067a9:
                        slot=11;strength=.22f;break;
                    default:continue;
                }
                if(!roof&&size.z>.001f)continue;
                int bay=RoundToInt(box.center.x/(name.EndsWith(" Skyline") ? 3.75f : 3f));
                int floor=RoundToInt(box.center.y/1.54f);
                for(int j=i;j<i+4;j++){
                    Vector3 p=points[j]-box.min;
                    float u=p.x/size.x, v=roof?p.z/size.z:p.y/size.y;
                    if(rgb==0x7ab1dc){
                        // A band of office windows sees only a slice of the sky.
                        int section=(bay+floor*3)&3;
                        if(section==0)slot=8;
                        v=v*.25f+.165f*section;
                        if((bay&1)==0)u=1-u;
                    }else if(slot==8||slot==9){
                        // The upper transom and the lower pane share a reflection.
                        if(rgb!=0x79bde5)v=Clamp01((points[j].y-1.11f)/1.98f);
                        u=(u+(bay&1))*.5f;
                        if((bay&2)!=0)u=1-u;
                    }
                    uv[j]=new Vector3(((slot%4)+.055f+.89f*u)*.25f,
                                      (3-slot/4+.055f+.89f*v)*.25f,strength);
                }
                painted=true;
            }
            if(painted)mesh.SetUVs(1,uv);
            return painted;
        }

        public GameObject Bake(string name,Material material,Transform parent=null,bool shadows=true,string directory="Assets/Demos/ALISGame/Art/SkyDeck/Generated/")
        {
            var path=directory+name+".asset";
            var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!m){m=new Mesh(); AssetDatabase.CreateAsset(m,path);}
            m.Clear();
            m.indexFormat=verts.Count>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16;
            m.SetVertices(verts);m.SetColors(colors);m.SetTriangles(indices,0);m.RecalculateNormals();m.RecalculateBounds();
            PaintArchitecture(m,name,roundedEquipment);
            EditorUtility.SetDirty(m);
            var obj=new GameObject(name);
            obj.transform.SetParent(parent,false);
            obj.AddComponent<MeshFilter>().sharedMesh=m;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            if(!shadows)renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return obj;
        }
    }
}
