using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// The level is built from scaled cubes. A normal cube stretches its texture over the whole
    /// face, so a 20 m floor would show one giant marble tile. This swaps the cube mesh for a
    /// box mesh whose UVs are measured in metres (1 UV unit = 1 m on every face).
    /// The material's Tiling then means "repeats per metre", the same on every surface.
    /// Meshes are cached as assets (one per box size), and get lightmap UVs for baking.
    /// </summary>
    public static class BoxUVMapper
    {
        private const string MeshFolder = "Assets/Art/Generated/Meshes";
        private static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        /// <summary>Re-meshes every box under <paramref name="root"/> that uses one of <paramref name="materials"/>.</summary>
        public static int Apply(Transform root, ICollection<Material> materials)
        {
            if (root == null) return 0;
            int count = 0;
            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!materials.Contains(renderer.sharedMaterial)) continue;
                if (Apply(renderer.gameObject)) count++;
            }
            return count;
        }

        /// <summary>Gives one box object metre-based UVs. Returns false if it isn't a box.</summary>
        public static bool Apply(GameObject go)
        {
            MeshFilter filter = go.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) return false;
            string meshName = filter.sharedMesh.name;
            if (meshName != "Cube" && !meshName.StartsWith("CT_Box_")) return false;

            Vector3 s = go.transform.lossyScale;
            Vector3 size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            filter.sharedMesh = GetMesh(size);
            return true;
        }

        private static Mesh GetMesh(Vector3 size)
        {
            string key = "CT_Box_" + F(size.x) + "x" + F(size.y) + "x" + F(size.z);
            if (cache.TryGetValue(key, out Mesh cached) && cached != null) return cached;

            string path = $"{MeshFolder}/{key}.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = Build(size);
                mesh.name = key;
                EditorUtil.EnsureFolder(MeshFolder);
                AssetDatabase.CreateAsset(mesh, path);
            }
            cache[key] = mesh;
            return mesh;
        }

        private static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        /// <summary>Unit cube (-0.5..0.5) like Unity's, but UVs are in metres for the given world size.</summary>
        private static Mesh Build(Vector3 size)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            // Each face: normal, the two in-plane axes (u, v) and their world lengths.
            AddFace(vertices, normals, uvs, triangles, Vector3.up,      Vector3.right,   Vector3.forward, size.x, size.z);
            AddFace(vertices, normals, uvs, triangles, Vector3.down,    Vector3.right,   Vector3.back,    size.x, size.z);
            AddFace(vertices, normals, uvs, triangles, Vector3.forward, Vector3.left,    Vector3.up,      size.x, size.y);
            AddFace(vertices, normals, uvs, triangles, Vector3.back,    Vector3.right,   Vector3.up,      size.x, size.y);
            AddFace(vertices, normals, uvs, triangles, Vector3.right,   Vector3.forward, Vector3.up,      size.z, size.y);
            AddFace(vertices, normals, uvs, triangles, Vector3.left,    Vector3.back,    Vector3.up,      size.z, size.y);

            Mesh mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents(); // needed for normal maps
            Unwrapping.GenerateSecondaryUVSet(mesh); // lightmap UVs (UV2), so baking still works
            return mesh;
        }

        private static void AddFace(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                                    Vector3 normal, Vector3 uAxis, Vector3 vAxis, float uLength, float vLength)
        {
            int start = v.Count;
            Vector3 centre = normal * 0.5f;
            Vector2[] corners = { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, 0.5f) };
            foreach (Vector2 c in corners)
            {
                v.Add(centre + uAxis * c.x + vAxis * c.y);
                n.Add(normal);
                uv.Add(new Vector2((c.x + 0.5f) * uLength, (c.y + 0.5f) * vLength));
            }
            // Unity draws clockwise triangles. For every face above Cross(normal, v) == u, so seen from
            // outside u points right and v points up, and 0-2-1 / 0-3-2 are clockwise (facing out).
            t.Add(start); t.Add(start + 2); t.Add(start + 1);
            t.Add(start); t.Add(start + 3); t.Add(start + 2);
        }
    }
}
