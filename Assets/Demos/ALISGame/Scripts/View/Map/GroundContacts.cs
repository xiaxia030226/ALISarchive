using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;

namespace SkyDeck
{
    // Collect soft grounding shadows into one draw, independent of shadow-map quality.
    public sealed class GroundContacts : MonoBehaviour
    {
        readonly List<Vector3> positions = new List<Vector3>(192);
        readonly List<Vector4> coords = new List<Vector4>(192);
        readonly List<int> indices = new List<int>(288);
        readonly List<Transform> props = new List<Transform>();
        readonly List<Vector4> footprints = new List<Vector4>();
        Mesh mesh;
        Material ink;
        Transform sector;
        BattleArena arena;

        internal static void Attach(Camera camera, BattleArena battle)
        {
            var go = new GameObject("Ground contacts");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,camera.gameObject.scene);
            var view = go.AddComponent<GroundContacts>();
            view.arena = battle;
            if (!battle.Chapter) view.Bind(GameObject.Find("Skyline • campus flight deck")?.transform);
        }

        public void Bind(Transform root)
        {
            sector = root;
            props.Clear();
            footprints.Clear();
            if (!root) return;
            foreach (var f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!f.sharedMesh) continue;
                var b = f.sharedMesh.bounds;
                float x = b.extents.x, z = b.extents.z;
                if (b.size.y < .17f || x > 3.1f || z > 2.1f || Mathf.Abs(f.transform.position.z) > 6.8f) continue;
                bool round = f.name == "Spring";
                if (f.name == "Cherry" || f.name == "Garden") { x=1.39f; z=.65f; }
                if (f.name.StartsWith("Exit ") || f.name.StartsWith("Lift ") || f.name.StartsWith("Trial Exit ")) continue;
                if (f.GetComponentInParent<Sector>() && b.min.y >= .03f) { x=.47f; z=.39f; }
                props.Add(f.transform);
                footprints.Add(new Vector4(x+.45f,z+.45f,round?0:1,.31f));
            }
        }

        public void BeginFrame(Vector3 pilot)
        {
            if (!mesh)
            {
                mesh = new Mesh {name="Ground contact batch"};
                mesh.MarkDynamic();
                ink = new Material(Resources.Load<Shader>("ALISGame/GroundContact"));
                gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=ink;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
            }
            positions.Clear();coords.Clear();indices.Clear();
            for(int i=0;i<props.Count;i++)
            {
                var t=props[i];
                if (!t || !t.gameObject.activeInHierarchy) continue;
                var p=footprints[i];
                Patch(t.position,p.x,p.y,p.z,p.w,t.eulerAngles.y);
            }
            Patch(pilot,.68f,.53f,0,.32f);
        }

        public void Patch(Vector3 center,float width,float depth,float square,float opacity,float yaw=0)
        {
            int start=positions.Count;
            center.y=.056f;
            var turn=Quaternion.Euler(0,yaw,0);
            var dx=turn*Vector3.right*width;
            var dz=turn*Vector3.forward*depth;
            positions.Add(center-dx-dz);positions.Add(center-dx+dz);
            positions.Add(center+dx+dz);positions.Add(center+dx-dz);
            coords.Add(new Vector4(-1,-1,square,opacity));coords.Add(new Vector4(-1,1,square,opacity));
            coords.Add(new Vector4(1,1,square,opacity));coords.Add(new Vector4(1,-1,square,opacity));
            indices.Add(start);indices.Add(start+1);indices.Add(start+2);
            indices.Add(start);indices.Add(start+2);indices.Add(start+3);
        }

        public void Flush()
        {
            mesh.Clear();
            mesh.SetVertices(positions);
            mesh.SetUVs(0,coords);
            mesh.SetTriangles(indices,0);
        }

        void LateUpdate()
        {
            if (arena==null) return;
            if (arena.Chapter)
            {
                Transform room=arena.RoomView ? arena.RoomView.transform : null;
                if (sector!=room) Bind(room);
                if (!room) { if (mesh) mesh.Clear(); return; }
            }
            BeginFrame(arena.Pos);
            if(arena.Cores!=null)
                foreach(var drop in arena.Cores.scraps)
                    if(drop.view.Visible)
                        Patch(drop.point,.71f,.54f,0,.48f/(1+drop.view.Elevation*2));
            foreach(var e in arena.enemies)
            {
                if (e.cloaked) continue;
                float size=e.kind==EnemyKind.Sentinel ? 1.86f : e.Large ? 1.28f : .88f;
                Patch(e.Position,size,size*.75f,0,.24f);
            }
            Flush();
        }

        void OnDestroy()
        {
            if (Application.isPlaying) { Destroy(mesh); Destroy(ink); }
            else { DestroyImmediate(mesh); DestroyImmediate(ink); }
        }
    }
}
