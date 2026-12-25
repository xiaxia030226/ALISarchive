using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace SkyDeck
{
    // 从专用角色资源创建网格、材质、绑定和动作，转换坐标。
    // Only the companion .aris asset opts in. Other GLBs remain available to general importers.
    [ScriptedImporter(2, "aris")]
    public sealed class ArisuImporter : ScriptedImporter
    {
        const string ShaderPath="Assets/Demos/ALISGame/Art/SkyDeck/Daylight.shader";
        public const string AssetPath="Assets/Demos/ALISGame/Art/Arisu.aris";
        // Schema for the tightly packed binary glTF exported by model_viewer.
#pragma warning disable 0649
        [Serializable] class Document {
            public Node[] nodes;
            public Geometry[] meshes;
            public Skin[] skins;
            public Surface[] materials;
            public Image[] images;
            public TextureRef[] textures;
            public View[] bufferViews;
            public Accessor[] accessors;
            public Motion[] animations;
        }
        [Serializable] class Node { public string name; public int[] children; public float[] translation,rotation,scale,weights; public int mesh,skin; }
        [Serializable] class Geometry { public string name; public Primitive[] primitives; }
        [Serializable] class Primitive { public Attributes attributes; public int material,indices; public Attributes[] targets; }
        [Serializable] class Attributes { public int POSITION,NORMAL,TEXCOORD_0,JOINTS_0,WEIGHTS_0; }
        [Serializable] class Skin { public int[] joints; public int inverseBindMatrices; }
        [Serializable] class Surface { public string name; public Pbr pbrMetallicRoughness; }
        [Serializable] class Pbr { public TextureRef baseColorTexture; }
        [Serializable] class TextureRef { public int source,index; }
        [Serializable] class Image { public string name; public int bufferView; }
        [Serializable] class View { public int byteOffset,byteLength,byteStride; }
        [Serializable] class Accessor { public int bufferView,byteOffset,count,componentType; }
        [Serializable] class Motion { public string name; public Channel[] channels; public Sampler[] samplers; }
        [Serializable] class Channel { public int sampler; public Target target; }
        [Serializable] class Target { public int node; public string path; }
        [Serializable] class Sampler { public int input,output; public string interpolation; }
#pragma warning restore 0649
        Document doc;
        byte[] bin;
        Transform[] bones;
        Material[] materials;
        GameObject root;

        public override void OnImportAsset(AssetImportContext ctx)
        {
            string filename=File.ReadAllText(ctx.assetPath).Trim();
            if(filename!="Arisu.glb")throw new InvalidDataException("Expected Arisu.glb");
            string source=Path.Combine(Path.GetDirectoryName(ctx.assetPath),filename).Replace('\\','/');
            ctx.DependsOnSourceAsset(source);
            ctx.DependsOnArtifact(ShaderPath);
            using(var stream=new BinaryReader(File.OpenRead(source))){
                if(stream.ReadUInt32()!=0x46546c67 || stream.ReadInt32()!=2 || stream.ReadInt32()!=stream.BaseStream.Length)
                    throw new InvalidDataException("Expected a complete GLB 2.0");
                int len=stream.ReadInt32();
                if(stream.ReadUInt32()!=0x4e4f534a)throw new InvalidDataException("Missing glTF JSON");
                doc=JsonUtility.FromJson<Document>(System.Text.Encoding.UTF8.GetString(stream.ReadBytes(len)));
                len=stream.ReadInt32();
                if(stream.ReadUInt32()!=0x004e4942)throw new InvalidDataException("Missing BIN");
                bin=stream.ReadBytes(len);
            }
            if(doc.bufferViews.Any(v=>v.byteStride!=0) || !doc.meshes.Any(m=>m.name=="Aris_Original_Body"))
                throw new InvalidDataException("This importer targets the regular Arisu.glb only.");
            root=new GameObject("Arisu");
            ctx.AddObjectToAsset("root",root);
            bones=doc.nodes.Select(n=>new GameObject(n.name).transform).ToArray();
            foreach(var t in bones)t.SetParent(root.transform,false);
            for(int i=0;i<bones.Length;i++){
                var n=doc.nodes[i];var t=bones[i];
                foreach(int child in n.children??Array.Empty<int>())bones[child].SetParent(t,false);
                if(n.translation?.Length==3)t.localPosition=Vector(n.translation,0);
                if(n.rotation?.Length==4)t.localRotation=new Quaternion(n.rotation[0],-n.rotation[1],-n.rotation[2],n.rotation[3]);
                if(n.scale?.Length==3)t.localScale=new Vector3(n.scale[0],n.scale[1],n.scale[2]);
            }
            CreateMaterials(ctx);
            for(int i=0;i<bones.Length;i++){
                var n=doc.nodes[i];
                // Mesh instances in this export are identity nodes named after the mesh.
                if(n.mesh>=0 && n.mesh<doc.meshes.Length && doc.meshes[n.mesh].name==n.name)
                    CreateMesh(ctx,n,bones[i]);
            }
            foreach(var motion in doc.animations){
                var clip=CreateClip(ctx,motion);
                if(clip.name=="Normal_Idle")clip.SampleAnimation(root,0);
            }
            ctx.SetMainObject(root);
        }

        byte[] Bytes(View v) {
            var b=new byte[v.byteLength];
            Buffer.BlockCopy(bin,v.byteOffset,b,0,b.Length);
            return b;
        }
        T[] Data<T>(int index,int width,int type) where T:struct {
            var a=doc.accessors[index];var view=doc.bufferViews[a.bufferView];
            T[] data=new T[a.count*width];
            if(a.componentType!=type||Buffer.ByteLength(data)+a.byteOffset>view.byteLength)
                throw new InvalidDataException("Unexpected accessor "+index);
            Buffer.BlockCopy(bin,view.byteOffset+a.byteOffset,data,0,Buffer.ByteLength(data));
            return data;
        }
        // Reflect X for Unity. Reflect both sides of each inverse bind matrix, too.
        static Vector3 Vector(float[] a,int i)=>new Vector3(-a[i],a[i+1],a[i+2]);
        Vector3[] Vectors(int index){
            var a=Data<float>(index,3,5126);
            return Enumerable.Range(0,a.Length/3).Select(i=>Vector(a,3*i)).ToArray();
        }
        void CreateMaterials(AssetImportContext ctx){
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            var textures=doc.images.Select(img=>{
                var tex=new Texture2D(2,2,TextureFormat.RGBA32,true){name=img.name,wrapMode=TextureWrapMode.Clamp};
                if(!tex.LoadImage(Bytes(doc.bufferViews[img.bufferView]),true))throw new InvalidDataException(img.name);
                ctx.AddObjectToAsset("image/"+img.name,tex);return tex;
            }).ToArray();
            materials=doc.materials.Select(s=>{
                string key=s.name;
                var m=new Material(shader){name=key,mainTexture=textures[doc.textures[s.pbrMetallicRoughness.baseColorTexture.index].source]};
                m.SetFloat("_Face",1);
                m.SetFloat("_Unlit",key.Contains("Face")||key.Contains("Eye")||key.Contains("Halo")?1:.38f);
                m.SetFloat("_Edge",key.EndsWith("Body")||key.EndsWith("Hair")||key.EndsWith("Weapon")?.0022f:0);
                m.SetFloat("_Cutout",key.Contains("_Mouth_")?.5f:0);
                if(key.EndsWith("Halo"))m.SetColor("_Tint",new Color(.28f,.89f,1));
                if(key.EndsWith("Eyebrow"))m.SetColor("_Tint",new Color(.17f,.18f,.3f));
                ctx.AddObjectToAsset("material/"+key,m);return m;
            }).ToArray();
        }
        void CreateMesh(AssetImportContext ctx,Node node,Transform t){
            var parts=doc.meshes[node.mesh].primitives;
            var a=parts[0].attributes;
            var mesh=new Mesh{name=node.name,vertices=Vectors(a.POSITION),normals=Vectors(a.NORMAL)};
            var uv=Data<float>(a.TEXCOORD_0,2,5126);
            mesh.uv=Enumerable.Range(0,mesh.vertexCount).Select(i=>new Vector2(uv[i*2],1-uv[i*2+1])).ToArray();
            mesh.subMeshCount=parts.Length;
            for(int p=0;p<parts.Length;p++){
                var indices=Data<int>(parts[p].indices,1,5125);
                for(int i=0;i<indices.Length;i+=3)(indices[i],indices[i+1])=(indices[i+1],indices[i]);
                mesh.SetTriangles(indices,p);
            }
            Renderer renderer;
            if(node.name=="Aris_Original_Halo"){
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                renderer=t.gameObject.AddComponent<MeshRenderer>();
            }else{
                var skin=doc.skins[node.skin];
                var indices=Data<ushort>(a.JOINTS_0,4,5123);
                var w=Data<float>(a.WEIGHTS_0,4,5126);
                var weights=new BoneWeight[mesh.vertexCount];
                for(int i=0;i<weights.Length;i++){
                    int j=i*4;
                    weights[i]=new BoneWeight{boneIndex0=indices[j],boneIndex1=indices[j+1],boneIndex2=indices[j+2],boneIndex3=indices[j+3],
                        weight0=w[j],weight1=w[j+1],weight2=w[j+2],weight3=w[j+3]};
                }
                mesh.boneWeights=weights;
                var inv=Data<float>(skin.inverseBindMatrices,16,5126);
                var bind=new Matrix4x4[skin.joints.Length];
                var mirror=Matrix4x4.Scale(new Vector3(-1,1,1));
                for(int i=0;i<bind.Length;i++){
                    for(int j=0;j<16;j++)bind[i][j]=inv[16*i+j];
                    bind[i]=mirror*bind[i]*mirror;
                }
                mesh.bindposes=bind;
                bool mouth=parts[0].targets?.Length>0;
                if(mouth)mesh.AddBlendShapeFrame("Hide",100,Vectors(parts[0].targets[0].POSITION),null,null);
                var skinRenderer=t.gameObject.AddComponent<SkinnedMeshRenderer>();
                skinRenderer.sharedMesh=mesh;
                skinRenderer.bones=skin.joints.Select(i=>bones[i]).ToArray();
                skinRenderer.rootBone=root.transform;
                skinRenderer.localBounds=new Bounds(Vector3.up*.5f,Vector3.one*3);
                skinRenderer.quality=SkinQuality.Bone4;
                if(mouth)skinRenderer.SetBlendShapeWeight(0,100*node.weights[0]);
                renderer=skinRenderer;
            }
            renderer.sharedMaterials=parts.Select(p=>materials[p.material]).ToArray();
            ctx.AddObjectToAsset("mesh/"+node.name,mesh);
        }

        AnimationClip CreateClip(AssetImportContext ctx,Motion motion){
            var clip=new AnimationClip{name=motion.name,legacy=true,frameRate=30};
            var bindings=new List<EditorCurveBinding>();
            var curves=new List<AnimationCurve>();
            foreach(var channel in motion.channels){
                var target=channel.target;
                var s=motion.samplers[channel.sampler];
                string path=AnimationUtility.CalculateTransformPath(bones[target.node],root.transform);
                bool blend=target.path=="weights", rotation=target.path=="rotation", position=target.path=="translation";
                int width=blend?1:rotation?4:3;
                var times=Data<float>(s.input,1,5126);
                var values=Data<float>(s.output,width,5126);
                bool cubic=s.interpolation=="CUBICSPLINE",step=s.interpolation=="STEP";
                for(int axis=0;axis<width;axis++){
                    float sign=blend?100:(position&&axis==0 || rotation&&(axis==1||axis==2))?-1:1;
                    string prop=blend?"blendShape.Hide":(position?"localPosition.":rotation?"localRotation.":"localScale.")+"xyzw"[axis];
                    var keys=new Keyframe[times.Length];
                    for(int i=0;i<times.Length;i++){
                        int j=(cubic?3*i+1:i)*width+axis;
                        float left=cubic?values[j-width]:step?float.PositiveInfinity:i==0?0:(values[j]-values[j-width])/(times[i]-times[i-1]);
                        float right=cubic?values[j+width]:step?float.PositiveInfinity:i==times.Length-1?0:(values[j+width]-values[j])/(times[i+1]-times[i]);
                        keys[i]=new Keyframe(times[i],values[j]*sign,left*sign,right*sign);
                    }
                    bindings.Add(EditorCurveBinding.FloatCurve(path,blend?typeof(SkinnedMeshRenderer):typeof(Transform),prop));
                    curves.Add(new AnimationCurve(keys));
                }
            }
            AnimationUtility.SetEditorCurves(clip,bindings.ToArray(),curves.ToArray());
            ctx.AddObjectToAsset("clip/"+motion.name,clip);
            return clip;
        }
    }
}
