using System.Linq;
using SON.Chapter;
using SON.Combat;
using SON.EditorTools.Combat;
using SON.EditorTools.World;
using SON.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SON.EditorTools.Chapter
{
    /// <summary>Gắn hình sprite cho SON và đưa bộ điều phối game (GameFlow, giao diện, âm thanh, cutscene) vào PersistentCore.</summary>
    public static class ChapterCoreBuilder
    {
        [MenuItem("SON/Chapter 1/3. Setup Player and Core Scene")]
        public static void Build()
        {
            EnsureLayer(WorldLayers.OneWay, "OneWay");
            BuildPlayer();
            BuildCore();
        }

        static void EnsureLayer(int index, string name)
        {
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty l = tags.FindProperty("layers").GetArrayElementAtIndex(index);
            if (l.stringValue == name) return;
            if (!string.IsNullOrEmpty(l.stringValue)) throw new System.InvalidOperationException($"Layer {index} đã dùng cho '{l.stringValue}'");
            l.stringValue = name;
            tags.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        static void BuildPlayer()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(CombatArenaBuilder.PlayerPrefabPath);
            try
            {
                Transform old = root.transform.Find("Visual_Placeholder");
                if (old != null) old.gameObject.SetActive(false);
                Transform v = root.transform.Find("Visual_Sprite");
                if (v == null)
                {
                    v = new GameObject("Visual_Sprite").transform;
                    v.SetParent(root.transform, false);
                }
                v.localPosition = Vector3.zero;
                var r = v.GetComponent<SpriteRenderer>();
                if (r == null) r = v.gameObject.AddComponent<SpriteRenderer>();
                var idle = SpriteSheets.Clip("son_idle");
                r.sprite = idle.frames[0];
                r.sharedMaterial = SpriteSheets.Mat("Sprite", "SON/Sprite", null, false);
                r.sortingOrder = SortOrder.Player;
                var a = v.GetComponent<SpriteActor>();
                if (a == null) a = v.gameObject.AddComponent<SpriteActor>();
                a.Configure(idle);
                if (v.GetComponent<SonAnimator>() == null) v.gameObject.AddComponent<SonAnimator>();
                if (v.GetComponent<WeaponView>() == null) v.gameObject.AddComponent<WeaponView>();
                if (root.GetComponent<FlaskBelt>() == null) root.AddComponent<FlaskBelt>();
                if (root.GetComponent<ToolBelt>() == null) root.AddComponent<ToolBelt>();
                if (root.GetComponent<SonSfx>() == null) root.AddComponent<SonSfx>();
                var so = new SerializedObject(root.GetComponent<OriMovementController>());
                so.FindProperty("visual").objectReferenceValue = v;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, CombatArenaBuilder.PlayerPrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static T On<T>(GameObject g) where T : Component { var c = g.GetComponent<T>(); return c != null ? c : g.AddComponent<T>(); }

        static void BuildCore()
        {
            var scene = EditorSceneManager.OpenScene(GreyboxRoomsBuilder.CorePath, OpenSceneMode.Single);
            GameObject game = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "[Game]");
            if (game == null) game = new GameObject("[Game]");
            GameObject Child(string n)
            {
                Transform t = game.transform.Find(n);
                if (t != null) return t.gameObject;
                var g = new GameObject(n);
                g.transform.SetParent(game.transform, false);
                return g;
            }
            var ui = Child("ChapterUI");
            On<ChapterUI>(ui);
            var audio = Child("Audio");
            On<AudioDirector>(audio);
            var cut = On<CutscenePlayer>(Child("Cutscene"));
            cut.Configure(new[] { "Than", "DatHoang", "DatHoang1", "ThanhPho", "ThanhPho_R", "MocRung", "MocRung_R", "MocDong", "MocDong_R", "Hall_MoQuang", "Hall_MoQuang", "ThoHem", "ThoHem_R", "Hall_ThanhPhoChim", "Hall_ThanhPhoChim", "ThuyThac", "ThuyThac_R", "Hall_MiengLua", "Hall_MiengLua", "HoaTro", "HoaTro_R" }.SelectMany(t => SpriteSheets.Layers.Select(l => SpriteSheets.BackdropTex(t, l))).ToArray());
            const string tuning = "Assets/_Project/Resources/StoryTuning.asset";
            if (AssetDatabase.LoadAssetAtPath<StoryTuningSO>(tuning) == null) AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<StoryTuningSO>(), tuning);
            var story = Child("Story");
            On<StoryDirector>(story);
            On<Qte>(story);
            On<LepCompanion>(Child("Lep"));
            On<GameFlow>(game).Configure(cut, ui, new Behaviour[0]);
            Camera cam = scene.GetRootGameObjects().Select(g => g.GetComponent<Camera>()).First(c => c != null);
            On<ScreenShake>(cam.gameObject);
            UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
            // khung hình: SON đứng hơi thấp hơn giữa màn hình để thấy nhiều trời, ít đất
            var composer = Object.FindAnyObjectByType<Unity.Cinemachine.CinemachinePositionComposer>(FindObjectsInactive.Include);
            if (composer != null)
            {
                var frame = composer.Composition;
                frame.ScreenPosition = new Vector2(0f, 0.17f);
                composer.Composition = frame;
                EditorUtility.SetDirty(composer);
            }
            foreach (Object o in new Object[] { cut, game.GetComponent<GameFlow>() }) EditorUtility.SetDirty(o);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
