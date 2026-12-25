using System.IO;
using System.Text;
using UnityEngine;

// The source GLB pose is baked once in Blender. Mesh instances share static GPU assets.
namespace SkyDeck
{
    internal sealed class YuukaProjection
    {
        static Mesh mesh;
        static Material[] materials;
        readonly Transform root;
        readonly MeshRenderer renderer;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        static void Load()
        {
            if (mesh) return;
            var shader = Resources.Load<Shader>("ALISGame/Chapter/Projection");
            var source = Resources.Load<TextAsset>("ALISGame/Chapter/Yuuka");
            using var stream = new MemoryStream(source.bytes);
            using var reader = new BinaryReader(stream);
            var vertices = new System.Collections.Generic.List<Vector3>();
            var uv = new System.Collections.Generic.List<Vector2>();
            var parts = new System.Collections.Generic.List<int[]>();
            var surfaces = new System.Collections.Generic.List<Material>();
            while (stream.Position < stream.Length)
            {
                int len = reader.ReadInt32(), mask = reader.ReadInt32(), count = reader.ReadInt32();
                string texture = Encoding.UTF8.GetString(reader.ReadBytes(len));
                var mat = new Material(shader) { mainTexture = Resources.Load<Texture2D>("ALISGame/Chapter/" + texture) };
                mat.SetFloat("_Mask", mask);
                surfaces.Add(mat);
                var triangles = new int[count];
                for (int i = 0; i < count; i++)
                {
                    triangles[i] = vertices.Count;
                    vertices.Add(new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle()));
                    uv.Add(new Vector2(reader.ReadSingle(), reader.ReadSingle()));
                }
                parts.Add(triangles);
            }
            mesh = new Mesh { name = "Pajama Yuuka", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = parts.Count;
            for (int i = 0; i < parts.Count; i++) mesh.SetTriangles(parts[i], i);
            // The pose file stores one vertex per triangle corner. Weld normals
            // by position without changing UV seams or the submesh boundaries.
            mesh.RecalculateNormals();
            var normals = mesh.normals;
            var sums = new System.Collections.Generic.Dictionary<Vector3, Vector3>();
            for (int i = 0; i < normals.Length; i++)
            {
                sums.TryGetValue(vertices[i], out var sum);
                sums[vertices[i]] = sum + normals[i];
            }
            for (int i = 0; i < normals.Length; i++)
            {
                var sum = sums[vertices[i]];
                if (sum.sqrMagnitude > .001f) normals[i] = sum.normalized;
            }
            mesh.normals = normals;
            mesh.RecalculateBounds();
            materials = surfaces.ToArray();
        }

        public YuukaProjection(Transform hull)
        {
            Load();
            foreach (var r in hull.GetComponentsInChildren<Renderer>()) r.enabled = false;
            root = new GameObject("大魔王优香").transform;
            root.position = BattleMath.Flat(hull.position);
            root.rotation = Quaternion.Euler(0, 220, 0);
            root.localScale = Vector3.one * 6;
            root.SetParent(hull, true);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = root.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Tick(Enemy e, BattleArena arena, float dt)
        {
            float lean = e.rush > 0 ? 17 : e.wind > 0 ? 9 : 2 * Mathf.Sin(arena.clock * 2);
            root.position = BattleMath.Flat(e.Position) + Vector3.up * (.08f + .06f * Mathf.Sin(arena.clock * 3));
            var yaw = Mathf.DeltaAngle(194, e.Rotation.eulerAngles.y);
            root.rotation = Quaternion.Slerp(root.rotation, Quaternion.Euler(lean, 194 + Mathf.Clamp(yaw, -65, 65), 0), dt * 9);
            bool overlap = BattleMath.Flat(e.Position - arena.Pos).sqrMagnitude < 14 || arena.rounds.Exists(Behind);
            block.SetFloat("_Fade", overlap ? .48f : 1);
            block.SetFloat("_Flash", e.Flash > 0 ? .45f : 0);
            renderer.SetPropertyBlock(block);
        }
        bool Behind(ProjectileModel p)
        {
            var d = p.Position - root.position;
            return Mathf.Abs(d.x) < 1.6f && d.z > -.75f && d.z < 4;
        }
    }
}
