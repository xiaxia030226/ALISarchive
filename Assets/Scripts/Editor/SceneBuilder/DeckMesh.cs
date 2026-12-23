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
            var r=Quaternion.Euler(tilt,yaw,roll);
            Vector3 p=new Vector3(x,y,z),u=r*Vector3.right*w*.5f,v=r*Vector3.up*h*.5f,t=r*Vector3.forward*d*.5f;
            Quad(p-u+v-t,p-u+v+t,p+u+v+t,p+u+v-t,color);
            Quad(p-u-v-t,p+u-v-t,p+u-v+t,p-u-v+t,color);
            Quad(p-u-v-t,p-u+v-t,p+u+v-t,p+u-v-t,color);
            Quad(p-u-v+t,p+u-v+t,p+u+v+t,p-u+v+t,color);
            Quad(p-u-v-t,p-u-v+t,p-u+v+t,p-u+v-t,color);
            Quad(p+u-v-t,p+u+v-t,p+u+v+t,p+u-v+t,color);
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
        public void Orb(float x,float y,float z,float w,float h,float d,int color,int sides=9)
        {
            Vector3 P(int i,int j){
                float a=PI*2*i/sides,b=PI*(j/6f-.5f);
                return new Vector3(x+w*Sin(a)*Cos(b),y+h*Sin(b),z+d*Cos(a)*Cos(b));
            }
            for(int i=0;i<sides;i++) for(int j=0;j<6;j++) Quad(P(i,j),P(i+1,j),P(i+1,j+1),P(i,j+1),color);
        }
        public GameObject Bake(string name,Material material,Transform parent=null,bool shadows=true,string directory="Assets/SkyDeck/Generated/")
        {
            var path=directory+name+".asset";
            var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!m){m=new Mesh(); AssetDatabase.CreateAsset(m,path);}
            m.Clear();
            m.indexFormat=verts.Count>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16;
            m.SetVertices(verts);m.SetColors(colors);m.SetTriangles(indices,0);m.RecalculateNormals();m.RecalculateBounds();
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