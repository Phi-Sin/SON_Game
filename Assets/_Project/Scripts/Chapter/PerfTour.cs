using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Đo bản xuất (P7-07): chạy <c>SON.exe -sontour &lt;thư mục&gt;</c> thì game tự đi qua từng khu, ghi tốc độ khung hình,
    /// lỗi console và một ảnh mỗi khu rồi thoát. Không có tham số thì lớp này không làm gì. Không đụng bản lưu thật.
    /// </summary>
    public class PerfTour : MonoBehaviour
    {
        string _dir;
        int _errors;
        string _first = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            string[] a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-sontour");
            if (i < 0 || i + 1 >= a.Length) return;
            WorldState.PathOverride = Path.Combine(Application.temporaryCachePath, "son_tour_save.json");
            if (File.Exists(WorldState.PathOverride)) File.Delete(WorldState.PathOverride);
            var go = new GameObject("PerfTour");
            DontDestroyOnLoad(go);
            go.AddComponent<PerfTour>()._dir = a[i + 1];
        }

        void OnEnable() => Application.logMessageReceived += Hear;
        void OnDisable() => Application.logMessageReceived -= Hear;
        void Hear(string m, string stack, LogType t) { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { _errors++; if (_first.Length == 0) _first = m; } }

        IEnumerator Start()
        {
            Directory.CreateDirectory(_dir);
            Application.runInBackground = true;
            GameFlow.SkipCutscenes = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            var log = new StringBuilder("khu\tnạp(s)\tkhung/giây\tkhung chậm nhất 1%(ms)\tlỗi\n");
            while (GameFlow.State != GameFlow.Mode.Title) yield return null;
            yield return new WaitForSecondsRealtime(1f);
            var seen = new HashSet<string>();
            var times = new List<float>(8192);
            foreach (GameFlow.TestStart t in GameFlow.TestStarts)
            {
                if (!seen.Add(t.Area)) continue;
                int before = _errors;
                float at = Time.realtimeSinceStartup;
                GameFlow.StartAt(t);
                yield return null;
                while ((GameFlow.State != GameFlow.Mode.Playing || Area.Current == null || Area.Current.areaName != t.Area) && Time.realtimeSinceStartup - at < 30f) yield return null;
                float load = Time.realtimeSinceStartup - at;
                yield return new WaitForSecondsRealtime(2f);
                times.Clear();
                float end = Time.realtimeSinceStartup + 3f, sum = 0f;
                while (Time.realtimeSinceStartup < end) { times.Add(Time.unscaledDeltaTime); sum += Time.unscaledDeltaTime; yield return null; }
                times.Sort();
                ScreenCapture.CaptureScreenshot(Path.Combine(_dir, t.Area + ".png"));
                yield return new WaitForSecondsRealtime(0.3f);
                log.Append(t.Area).Append('\t').Append(load.ToString("0.0")).Append('\t').Append((times.Count / sum).ToString("0")).Append('\t')
                    .Append((times[Mathf.Clamp((int)(times.Count * 0.99f), 0, times.Count - 1)] * 1000f).ToString("0.0")).Append('\t').Append(_errors - before).Append('\n');
            }
            log.Append("lỗi ").Append(_errors).Append(' ').Append(_first).Append('\n').Append(SystemInfo.graphicsDeviceName).Append(' ').Append(Screen.width).Append('x').Append(Screen.height).Append('\n');
            File.WriteAllText(Path.Combine(_dir, "do.txt"), log.ToString());
            Application.Quit();
        }
    }
}
