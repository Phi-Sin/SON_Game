using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using SON.Chapter;
using SON.EditorTools.World;
using UnityEditor;
using UnityEngine;

namespace SON.EditorTools.Chapter
{
    /// <summary>
    /// Folder nguồn âm thanh <c>Assets/_Project/Audio/Source</c>: thả file đúng tên là game dùng ngay, không cần kéo thả trong Inspector.
    /// <c>ten.wav</c> hoặc nhiều biến thể <c>ten_1.wav</c>, <c>ten_2.wav</c> (chọn ngẫu nhiên). Nhạc và tiếng nền tự đặt chế độ stream.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // bảng hằng
    public class AudioSourceImporter : AssetPostprocessor
    {
        public const string Root = "Assets/_Project/Audio/Source";
        /// <summary>File do <c>Tools/son-audio</c> tự tổng hợp; file cùng khóa trong <see cref="Root"/> được ưu tiên.</summary>
        public const string Generated = "Assets/_Project/Audio/Generated";
        public const string LibraryPath = "Assets/_Project/Data/Audio/AudioLibrary.asset";
        static readonly string[] Folders = { "Music", "Ambience", "SFX/Player", "SFX/Combat", "SFX/Enemies", "SFX/World", "SFX/UI", "Voice" };

        /// <summary>Tiếng nền tạm đã có trong project, dùng khi folder nguồn chưa có file cùng khóa.</summary>
        static readonly (string key, string path)[] Fallback =
        {
            ("amb_wasteland", "Assets/_Project/Audio/Ambience/Amb_Hub_Ash.wav"),
            ("amb_wasteland_alive", "Assets/_Project/Audio/Ambience/Amb_Hub_Alive.wav"),
            ("amb_city", "Assets/_Project/Audio/Ambience/Amb_Kim.wav"),
            ("amb_city_alive", "Assets/_Project/Audio/Ambience/Amb_Kim_Restored.wav"),
            ("amb_moc", "Assets/_Project/Audio/Ambience/Amb_Moc.wav"),
            ("amb_moc_alive", "Assets/_Project/Audio/Ambience/Amb_Moc_Restored.wav"),
            ("amb_tho", "Assets/_Project/Audio/Ambience/Amb_Tho.wav"),
            ("amb_tho_alive", "Assets/_Project/Audio/Ambience/Amb_Tho_Restored.wav"),
            ("amb_thuy", "Assets/_Project/Audio/Ambience/Amb_Thuy.wav"),
            ("amb_thuy_alive", "Assets/_Project/Audio/Ambience/Amb_Thuy_Restored.wav"),
            ("amb_hoa", "Assets/_Project/Audio/Ambience/Amb_Hoa.wav"),
            ("amb_hoa_alive", "Assets/_Project/Audio/Ambience/Amb_Hoa_Restored.wav"),
            ("amb_cave", "Assets/_Project/Audio/Ambience/Amb_Hoa.wav"),
            // tiếng tít hội thoại, QTE và phân cảnh: bản tự tổng hợp, Phi thả file cùng khóa vào Source là thay ngay
            ("ui_talk", "Assets/_Project/Audio/UI/Talk_Blip.wav"),
            ("lep_chirp", "Assets/_Project/Audio/UI/Lep_Chirp.wav"),
            ("qte_show", "Assets/_Project/Audio/UI/Qte_Show.wav"),
            ("qte_hit", "Assets/_Project/Audio/UI/Qte_Hit.wav"),
            ("qte_miss", "Assets/_Project/Audio/UI/Qte_Miss.wav"),
            ("scene_wonder", "Assets/_Project/Audio/UI/Wonder.wav"),
            ("puzzle_chime", "Assets/_Project/Audio/UI/Chime.wav"),
        };

        void OnPreprocessAudio()
        {
            if (!Ours(assetPath)) return;
            var ai = (AudioImporter)assetImporter;
            bool voice = assetPath.Contains("/Voice/"), longClip = voice || assetPath.Contains("/Music/") || assetPath.Contains("/Ambience/");
            AudioImporterSampleSettings s = ai.defaultSampleSettings;
            s.loadType = longClip ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = longClip ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            s.quality = voice ? 0.5f : 0.7f;
            s.preloadAudioData = !longClip;
            ai.defaultSampleSettings = s;
            ai.loadInBackground = longClip;
        }

        static bool Ours(string p) => p.StartsWith(Root + "/") || p.StartsWith(Generated + "/");

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool hit = imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(p => Ours(p) && !p.EndsWith(".md") && !p.EndsWith(".keep"));
            if (hit) EditorApplication.delayCall += () => Refresh();
        }

        [MenuItem("SON/Chapter 1/Refresh Audio Library")]
        static void Menu()
        {
            AudioLibrarySO lib = Refresh();
            Debug.Log($"[SON] Thư viện âm thanh có {lib.entries.Length} khóa: {string.Join(", ", lib.entries.Select(e => e.key))}");
        }

        public static AudioLibrarySO Refresh()
        {
            foreach (string f in Folders) WorldManifestImporter.EnsureFolder(Root + "/" + f);
            WorldManifestImporter.EnsureFolder(Path.GetDirectoryName(LibraryPath).Replace('\\', '/'));
            var map = new SortedDictionary<string, List<AudioClip>>(StringComparer.Ordinal);
            Collect(Root, map);
            var own = new SortedDictionary<string, List<AudioClip>>(StringComparer.Ordinal);
            if (AssetDatabase.IsValidFolder(Generated)) Collect(Generated, own);
            foreach (var kv in own) if (!map.ContainsKey(kv.Key)) map[kv.Key] = kv.Value;
            foreach (var (key, path) in Fallback)
            {
                if (map.ContainsKey(key)) continue;
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null) map[key] = new List<AudioClip> { clip };
            }
            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrarySO>(LibraryPath);
            if (lib == null) { lib = ScriptableObject.CreateInstance<AudioLibrarySO>(); AssetDatabase.CreateAsset(lib, LibraryPath); }
            lib.entries = map.Select(kv => new AudioLibrarySO.Entry { key = kv.Key, clips = kv.Value.OrderBy(c => c.name, StringComparer.Ordinal).ToArray() }).ToArray();
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssetIfDirty(lib);
            return lib;
        }

        static void Collect(string root, SortedDictionary<string, List<AudioClip>> map)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { root }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                if (clip == null) continue;
                string key = Regex.Replace(Path.GetFileNameWithoutExtension(p).ToLowerInvariant(), "_\\d+$", "");
                if (!map.TryGetValue(key, out var list)) map[key] = list = new List<AudioClip>();
                list.Add(clip);
            }
        }
    }
}
