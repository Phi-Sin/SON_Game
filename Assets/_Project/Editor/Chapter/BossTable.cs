using SON.Chapter;
using UnityEditor;
using UnityEngine;

namespace SON.EditorTools.Chapter
{
    /// <summary>
    /// Boss khổng lồ của từng vùng: chung bộ xương <see cref="ColossusBoss"/> (thân, đầu, hai tay, chín điểm yếu), khác hình, chiêu và danh tính.
    /// Hình lấy từ atlas <c>Props_&lt;atlas&gt;</c> do Tools/son-art/build-colossus.mjs vẽ.
    /// </summary>
    public static class BossTable
    {
        public struct Look { public string atlas; public Color glow, eyeColor, beam, light; public Vector2 eye; }

        public static Look Of(string id) => id switch
        {
            "goblin" => new Look { atlas = "Colossus", glow = new Color(1f, 0.62f, 0.28f), eyeColor = new Color(1f, 0.55f, 0.2f, 0.1f), beam = new Color(1f, 0.62f, 0.25f), light = new Color(1f, 0.45f, 0.16f), eye = new Vector2(2.75f, 6.2f) },
            "vien" => new Look { atlas = "Vien", glow = new Color(0.62f, 1f, 0.42f), eyeColor = new Color(0.95f, 0.45f, 0.75f, 0.1f), beam = new Color(0.7f, 1f, 0.4f), light = new Color(0.5f, 0.95f, 0.45f), eye = new Vector2(2.35f, 6.3f) },
            _ => throw new System.InvalidOperationException($"Boss lạ '{id}'"),
        };

        public static ColossusTuningSO Tuning(string id)
        {
            string path = id == "goblin" ? "Assets/_Project/Data/Enemies/Chapter1/ColossusTuning.asset" : $"Assets/_Project/Data/Enemies/Bosses/Colossus_{id}.asset";
            var t = AssetDatabase.LoadAssetAtPath<ColossusTuningSO>(path);
            if (t != null) return t;
            t = ScriptableObject.CreateInstance<ColossusTuningSO>();
            t.Defaults(id);
            World.WorldManifestImporter.EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            AssetDatabase.CreateAsset(t, path);
            return t;
        }
    }
}
