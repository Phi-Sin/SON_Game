using System.IO;
using System.Linq;
using SON.Combat;
using SON.Core;
using SON.EditorTools.VFX;
using SON.EditorTools.World;
using SON.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SON.EditorTools.Combat
{
    /// <summary>
    /// GĐ2: dựng phòng thử chiến đấu (hình nộm 5 hệ + cụm 3 hình nộm Kim để thử sóng nổ / thiêu đốt / chém xuyên / chiêu diện rộng),
    /// nạp hiệu ứng pixelfx, tạo dữ liệu (<c>CombatTuning_Default</c>, <c>ElementalMatrix</c>, 5 bộ chiêu, thư viện hiệu ứng),
    /// prefab hình nộm, và gắn chiến đấu vào prefab SON.
    /// Chạy lại là dựng lại từ đầu.
    /// </summary>
    public static class CombatArenaBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Combat_Arena.unity";
        public const string TuningPath = "Assets/_Project/Data/Elements/CombatTuning_Default.asset";
        public const string MatrixPath = "Assets/_Project/Data/Elements/ElementalMatrix.asset";
        public const string DummyPath = "Assets/_Project/Prefabs/Combat/TrainingDummy.prefab";
        public const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/SON_Player.prefab";
        const string InputPath = "Assets/InputSystem_Actions.inputactions";
        const string DummyMatPath = "Assets/_Project/Art/Materials/M_Dummy_Placeholder.mat";
        const string SlashMatPath = "Assets/_Project/Art/Materials/M_Slash_Placeholder.mat";

        [MenuItem("SON/Combat/Build Combat Arena (phòng hình nộm)")]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static CombatTuningSO EnsureTuning()
        {
            var t = AssetDatabase.LoadAssetAtPath<CombatTuningSO>(TuningPath);
            if (t == null)
            {
                WorldManifestImporter.EnsureFolder(Path.GetDirectoryName(TuningPath).Replace('\\', '/'));
                t = ScriptableObject.CreateInstance<CombatTuningSO>();
                AssetDatabase.CreateAsset(t, TuningPath);
            }
            if (AssetDatabase.LoadAssetAtPath<ElementalMatrixSO>(MatrixPath) == null)
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<ElementalMatrixSO>(), MatrixPath);
            return t;
        }

        static Material EnsureMaterial(string path, bool transparent)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            WorldManifestImporter.EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            var shader = Shader.Find(transparent ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            m = new Material(shader) { enableInstancing = true };
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        public static GameObject EnsureDummyPrefab(CombatTuningSO tuning)
        {
            WorldManifestImporter.EnsureFolder(Path.GetDirectoryName(DummyPath).Replace('\\', '/'));
            var mat = EnsureMaterial(DummyMatPath, false);
            var root = new GameObject("TrainingDummy");
            try
            {
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.DestroyImmediate(body.GetComponent<Collider>());
                body.name = "Body_Placeholder";
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                body.transform.localScale = new Vector3(1.4f, 1.6f, 1.4f);
                body.GetComponent<MeshRenderer>().sharedMaterial = mat;

                var target = root.AddComponent<CombatTarget>();
                target.Configure(tuning, ElementType.Kim, 60f, 150f);
                root.AddComponent<CombatTargetView>();
                root.AddComponent<CombatTargetFx>();
                return PrefabUtility.SaveAsPrefabAsset(root, DummyPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        /// <summary>Gắn PlayerCombat + bảng hiển thị chiến đấu vào prefab SON, nối các phím trong InputSystem_Actions.</summary>
        public static void EnsurePlayerCombat(CombatTuningSO tuning, CombatVfxSO vfx, ElementMovesetSO[] movesets)
        {
            var refs = AssetDatabase.LoadAllAssetsAtPath(InputPath).OfType<InputActionReference>().ToArray();
            InputActionReference Ref(string action)
            {
                var r = refs.FirstOrDefault(x => x.action != null && x.action.name == action);
                if (r == null) throw new System.InvalidOperationException($"Thiếu action '{action}' trong {InputPath}");
                return r;
            }

            var slashMat = EnsureMaterial(SlashMatPath, true);
            var dew = GreyboxKit.Load(GreyboxKit.DewDrop);
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var combat = root.GetComponent<PlayerCombat>();
                if (combat == null) combat = root.AddComponent<PlayerCombat>();
                if (root.GetComponent<CombatDebugView>() == null) root.AddComponent<CombatDebugView>();
                // P2-12: máu (trúng đòn, ngã, hồi sinh) + túi tài nguyên
                if (root.GetComponent<PlayerHealth>() == null) root.AddComponent<PlayerHealth>();
                if (root.GetComponent<SON.Progression.PlayerInventory>() == null) root.AddComponent<SON.Progression.PlayerInventory>();

                Transform slashT = root.transform.Find("Slash_Placeholder");
                if (slashT == null)
                {
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Object.DestroyImmediate(q.GetComponent<Collider>());
                    q.name = "Slash_Placeholder";
                    q.transform.SetParent(root.transform, false);
                    slashT = q.transform;
                }
                var slashR = slashT.GetComponent<MeshRenderer>();
                slashR.sharedMaterial = slashMat;
                slashR.shadowCastingMode = ShadowCastingMode.Off;
                slashR.enabled = false;

                var so = new SerializedObject(combat);
                so.FindProperty("tuning").objectReferenceValue = tuning;
                so.FindProperty("vfx").objectReferenceValue = vfx;
                var sets = so.FindProperty("movesets");
                sets.arraySize = movesets.Length;
                for (int i = 0; i < movesets.Length; i++) sets.GetArrayElementAtIndex(i).objectReferenceValue = movesets[i];
                so.FindProperty("attack").objectReferenceValue = Ref("Attack");
                so.FindProperty("skill").objectReferenceValue = Ref("Skill");
                so.FindProperty("ultimate").objectReferenceValue = Ref("Ultimate");
                so.FindProperty("elementPrevious").objectReferenceValue = Ref("Previous");
                so.FindProperty("elementNext").objectReferenceValue = Ref("Next");
                so.FindProperty("elementWheel").objectReferenceValue = Ref("ElementWheel");
                var slots = so.FindProperty("elementSlots");
                slots.arraySize = 5;
                for (int i = 0; i < 5; i++) slots.GetArrayElementAtIndex(i).objectReferenceValue = Ref("Element" + (i + 1));
                so.FindProperty("slash").objectReferenceValue = slashR;
                so.FindProperty("dewPrefab").objectReferenceValue = dew != null ? dew.GetComponent<BashTarget>() : null;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        public static Scene Build()
        {
            GreyboxKit.Build();
            var tuning = EnsureTuning();
            PixelfxImporter.ImportAll();
            var vfx = CombatContentBuilder.EnsureVfxLibrary();
            var movesets = CombatContentBuilder.EnsureMovesets(false);
            var dummy = EnsureDummyPrefab(tuning);
            EnsurePlayerCombat(tuning, vfx, movesets);
            AssetDatabase.SaveAssets();

            EditorSceneManager.OpenScene(GreyboxRoomsBuilder.CorePath, OpenSceneMode.Single);
            Scene scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            foreach (var g in scene.GetRootGameObjects()) Object.DestroyImmediate(g);

            var b = new GreyboxRoomsBuilder.Builder(scene);
            for (float x = -48f; x < 48f; x += 16f) b.Place("Ground_16x4", x, -4f);
            for (float y = 0f; y < 18f; y += 6f)
            {
                b.Place("Wall_1x6", -48f, y);
                b.Place("Wall_1x6", 47f, y);
            }
            b.Room("Room_Arena", -48f, 48f, -6f, 28f);
            b.Spawn(new Vector2(-40f, 0.5f));
            b.Dew(-34f, 5f); // thử LT: gần giọt sương thì LT là Bash, xa thì LT mở bánh xe

            var dummies = new GameObject("Dummies");
            SceneManager.MoveGameObjectToScene(dummies, scene);
            void Dummy(ElementType e, float x)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(dummy, scene);
                go.name = "Dummy_" + e;
                go.transform.SetParent(dummies.transform, false);
                go.transform.position = new Vector3(x, 0f, 0f);
                var so = new SerializedObject(go.GetComponent<CombatTarget>());
                so.FindProperty("element").enumValueIndex = (int)e;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Hàng 5 hệ theo ngôi sao Tương Khắc, cách nhau 8 u (mỗi nhát chỉ trúng một con)
            Dummy(ElementType.Kim, -28f);
            Dummy(ElementType.Moc, -20f);
            Dummy(ElementType.Tho, -12f);
            Dummy(ElementType.Thuy, -4f);
            Dummy(ElementType.Hoa, 4f);
            // Cụm 3 Kim cách 3 u (trong bán kính 4 u): sóng nổ Phá Giáp lan, Hỏa Thiêu Lâm lan, Tinh Luyện Bạc Sắc chém xuyên
            Dummy(ElementType.Kim, 22f);
            Dummy(ElementType.Kim, 25f);
            Dummy(ElementType.Kim, 28f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            GreyboxRoomsBuilder.AddToBuildSettings(ScenePath);
            return scene;
        }
    }
}
