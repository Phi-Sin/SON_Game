using System.Collections.Generic;
using System.IO;
using SON.Player;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SON.EditorTools.World
{
    /// <summary>
    /// P1-15: bộ khối greybox 3D "bậc thang" (spec §8.2: midwall thành khối 3D bậc thang).
    /// Mỗi khối có tầng trước (Z −2 → +2, có va chạm, SON chạy ở Z = 0) và với khối thấp thêm một tầng sau (Z +2 → +6) cao hơn 1 u,
    /// chỉ để nhìn. UV theo đơn vị thế giới: 1 u = 16 texel, đúng mật độ 16 PPU của sprite (chống "mixels").
    /// Gốc mỗi khối ở góc dưới-trái của mặt trước để xếp theo lưới 1 u.
    /// </summary>
    [NoAutoStaticsCleanup] // chỉ có bảng hằng
    public static class GreyboxKit
    {
        public const string PrefabDir = "Assets/_Project/Prefabs/Greybox";
        public const string ArtDir = "Assets/_Project/Art/Terrain3D/Greybox";
        public const int WorldLayer = 7;
        const float FrontMin = -2f, FrontMax = 2f, BackMax = 6f, BackRise = 1f;

        /// <summary>Tên khối → (rộng, cao, có tầng sau).</summary>
        public static readonly (string name, int w, int h, bool back)[] Blocks =
        {
            ("Block_1x1", 1, 1, true),
            ("Block_2x2", 2, 2, true),
            ("Slab_4x1", 4, 1, true),
            ("Slab_8x1", 8, 1, true),
            ("Ground_16x4", 16, 4, true),
            ("Wall_1x6", 1, 6, false),
            ("Pillar_2x8", 2, 8, false),
        };

        public const string Stairs = "Stairs_3";
        /// <summary>Dốc pixel: 8 bậc, mỗi bậc rộng 0.5 u cao 0.25 u (4 px) — SON đi bộ lên/xuống không cần nhảy.</summary>
        public const string RampUp = "RampUp_4x2", RampDown = "RampDown_4x2";
        public const string DewDrop = "DewDrop";

        [MenuItem("SON/Greybox/Rebuild Kit (bộ khối bậc thang)")]
        public static void Build()
        {
            WorldManifestImporter.EnsureFolder(PrefabDir);
            WorldManifestImporter.EnsureFolder(ArtDir + "/Meshes");
            var tex = GridTexture(ArtDir + "/T_Greybox_Grid.png");
            var front = Mat(ArtDir + "/M_Greybox_Kit.mat", tex, new Color(0.56f, 0.58f, 0.66f));
            var back = Mat(ArtDir + "/M_Greybox_KitBack.mat", tex, new Color(0.38f, 0.39f, 0.5f));

            foreach (var b in Blocks)
            {
                var boxes = new List<(Vector3 min, Vector3 max, int sub)> { (new Vector3(0, 0, FrontMin), new Vector3(b.w, b.h, FrontMax), 0) };
                if (b.back) boxes.Add((new Vector3(0, 0, FrontMax), new Vector3(b.w, b.h + BackRise, BackMax), 1));
                SavePrefab(b.name, boxes, front, back, new[] { (new Vector2(b.w * 0.5f, b.h * 0.5f), new Vector2(b.w, b.h)) });
            }

            // Cầu thang 3 bậc, mỗi bậc rộng 2 u cao 1 u, tầng sau cũng bậc thang
            var stairBoxes = new List<(Vector3, Vector3, int)>();
            var stairCols = new List<(Vector2, Vector2)>();
            for (int i = 0; i < 3; i++)
            {
                stairBoxes.Add((new Vector3(i * 2, 0, FrontMin), new Vector3(i * 2 + 2, i + 1, FrontMax), 0));
                stairBoxes.Add((new Vector3(i * 2, 0, FrontMax), new Vector3(i * 2 + 2, i + 1 + BackRise, BackMax), 1));
                stairCols.Add((new Vector2(i * 2 + 1, (i + 1) * 0.5f), new Vector2(2, i + 1)));
            }
            SavePrefab(Stairs, stairBoxes, front, back, stairCols.ToArray());

            Ramp(RampUp, true, front, back);
            Ramp(RampDown, false, front, back);

            SaveDewDrop();
            AssetDatabase.SaveAssets();
        }

        static void Ramp(string name, bool up, Material front, Material back)
        {
            const int steps = 8;
            const float stepW = 0.5f, stepH = 0.25f;
            var boxes = new List<(Vector3, Vector3, int)>();
            var cols = new List<(Vector2, Vector2)>();
            for (int i = 0; i < steps; i++)
            {
                float h = (up ? i + 1 : steps - i) * stepH;
                float x0 = i * stepW, x1 = x0 + stepW;
                boxes.Add((new Vector3(x0, 0, FrontMin), new Vector3(x1, h, FrontMax), 0));
                boxes.Add((new Vector3(x0, 0, FrontMax), new Vector3(x1, h + BackRise, BackMax), 1));
                cols.Add((new Vector2(x0 + stepW * 0.5f, h * 0.5f), new Vector2(stepW, h)));
            }
            SavePrefab(name, boxes, front, back, cols.ToArray());
        }

        public static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{name}.prefab");

        static void SavePrefab(string name, List<(Vector3 min, Vector3 max, int sub)> boxes, Material front, Material back,
            (Vector2 center, Vector2 size)[] colliders)
        {
            string meshPath = $"{ArtDir}/Meshes/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            BuildMesh(mesh, boxes);
            mesh.name = name;
            EditorUtility.SetDirty(mesh);

            var go = new GameObject(name) { layer = WorldLayer, isStatic = true };
            try
            {
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = mesh.subMeshCount > 1 ? new[] { front, back } : new[] { front };
                r.shadowCastingMode = ShadowCastingMode.On;
                foreach (var c in colliders)
                {
                    var col = go.AddComponent<BoxCollider>();
                    col.center = new Vector3(c.center.x, c.center.y, 0f);
                    col.size = new Vector3(c.size.x, c.size.y, FrontMax - FrontMin);
                }
                PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/{name}.prefab");
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Hộp với UV theo đơn vị thế giới trên từng mặt (1 u = 1 ô lưới 16 texel).</summary>
        static void BuildMesh(Mesh mesh, List<(Vector3 min, Vector3 max, int sub)> boxes)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            int subCount = 1;
            foreach (var b in boxes) subCount = Mathf.Max(subCount, b.sub + 1);
            var tris = new List<int>[subCount];
            for (int i = 0; i < subCount; i++) tris[i] = new List<int>();

            void Face(int sub, Vector3 n, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int s = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                for (int i = 0; i < 4; i++) normals.Add(n);
                uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
                tris[sub].AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
            }

            foreach (var (mn, mx, sub) in boxes)
            {
                // trước (−Z, hướng camera)
                Face(sub, Vector3.back, new Vector3(mn.x, mn.y, mn.z), new Vector3(mn.x, mx.y, mn.z), new Vector3(mx.x, mx.y, mn.z), new Vector3(mx.x, mn.y, mn.z),
                    new Vector2(mn.x, mn.y), new Vector2(mn.x, mx.y), new Vector2(mx.x, mx.y), new Vector2(mx.x, mn.y));
                // sau (+Z)
                Face(sub, Vector3.forward, new Vector3(mx.x, mn.y, mx.z), new Vector3(mx.x, mx.y, mx.z), new Vector3(mn.x, mx.y, mx.z), new Vector3(mn.x, mn.y, mx.z),
                    new Vector2(-mx.x, mn.y), new Vector2(-mx.x, mx.y), new Vector2(-mn.x, mx.y), new Vector2(-mn.x, mn.y));
                // trên (+Y)
                Face(sub, Vector3.up, new Vector3(mn.x, mx.y, mn.z), new Vector3(mn.x, mx.y, mx.z), new Vector3(mx.x, mx.y, mx.z), new Vector3(mx.x, mx.y, mn.z),
                    new Vector2(mn.x, mn.z), new Vector2(mn.x, mx.z), new Vector2(mx.x, mx.z), new Vector2(mx.x, mn.z));
                // dưới (−Y)
                Face(sub, Vector3.down, new Vector3(mn.x, mn.y, mx.z), new Vector3(mn.x, mn.y, mn.z), new Vector3(mx.x, mn.y, mn.z), new Vector3(mx.x, mn.y, mx.z),
                    new Vector2(mn.x, mx.z), new Vector2(mn.x, mn.z), new Vector2(mx.x, mn.z), new Vector2(mx.x, mx.z));
                // trái (−X)
                Face(sub, Vector3.left, new Vector3(mn.x, mn.y, mx.z), new Vector3(mn.x, mx.y, mx.z), new Vector3(mn.x, mx.y, mn.z), new Vector3(mn.x, mn.y, mn.z),
                    new Vector2(-mx.z, mn.y), new Vector2(-mx.z, mx.y), new Vector2(-mn.z, mx.y), new Vector2(-mn.z, mn.y));
                // phải (+X)
                Face(sub, Vector3.right, new Vector3(mx.x, mn.y, mn.z), new Vector3(mx.x, mx.y, mn.z), new Vector3(mx.x, mx.y, mx.z), new Vector3(mx.x, mn.y, mx.z),
                    new Vector2(mn.z, mn.y), new Vector2(mn.z, mx.y), new Vector2(mx.z, mx.y), new Vector2(mx.z, mn.y));
            }

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = subCount;
            for (int i = 0; i < subCount; i++) mesh.SetTriangles(tris[i], i);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
        }

        static void SaveDewDrop()
        {
            const string matPath = "Assets/_Project/Art/Materials/M_BashTarget.mat";
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            try
            {
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.name = DewDrop;
                go.transform.localScale = Vector3.one * 0.9f;
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
                go.AddComponent<BashTarget>();
                PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/{DewDrop}.prefab");
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Ô lưới 16×16: nền sáng, viền trái-dưới tối 1 px, chấm giữa — nhìn rõ mật độ texel.</summary>
        static Texture2D GridTexture(string path)
        {
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    float v = 0.9f;
                    if (x == 0 || y == 0) v = 0.62f;
                    else if (x == 15 || y == 15) v = 0.97f;
                    else if ((x == 7 || x == 8) && (y == 7 || y == 8)) v = 0.78f;
                    else if (((x * 7 + y * 13) % 11) == 0) v = 0.86f;
                    tex.SetPixel(x, y, new Color(v, v, v, 1f));
                }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return WorldManifestImporter.ConfigureTexture(path, TextureWrapMode.Repeat, TextureWrapMode.Repeat, FilterMode.Point);
        }

        static Material Mat(string path, Texture tex, Color tint)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", 0.1f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
