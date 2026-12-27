using System.Collections.Generic;
using SON.Chapter;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SON.EditorTools.Chapter
{
    /// <summary>Xuất bản chạy Windows: scene gốc và mọi khu chơi, bỏ các phòng thử. Ra thư mục Builds (không vào git).</summary>
    public static class PlayerBuilder
    {
        public const string Output = "Builds/SON_Windows/SON.exe";

        [MenuItem("SON/Build/Windows Demo")]
        public static void Windows() => Debug.Log("[SON] " + Build(false));

        public static string Build(bool development)
        {
            var scenes = new List<string> { "Assets/_Project/Scenes/PersistentCore.unity" };
            foreach (Realm r in Realms.All)
                foreach (string a in r.Areas) scenes.Add($"Assets/_Project/Scenes/Chapter{r.Chapter}/{Realms.SceneOf(a)}.unity");
            BuildReport rep = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = Output,
                target = BuildTarget.StandaloneWindows64,
                options = development ? BuildOptions.Development : BuildOptions.None,
            });
            BuildSummary s = rep.summary;
            return $"{s.result}: {s.totalErrors} lỗi, {s.totalSize / 1048576} MB, {s.totalTime.TotalSeconds:0} giây, {s.outputPath}";
        }
    }
}
