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

        // khung chậm: phần nào tốn (chỉ có số ở bản Development, xem PlayerBuilder)
        readonly FrameTiming[] _ft = new FrameTiming[1];
        readonly List<FrameTiming> _all = new List<FrameTiming>(4096);
        void Take()
        {
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, _ft) == 1 && (_all.Count == 0 || _all[_all.Count - 1].frameStartTimestamp != _ft[0].frameStartTimestamp)) _all.Add(_ft[0]);
        }
        void Slow(StringBuilder log, string area)
        {
            int n = 0; double main = 0, wait = 0, render = 0, gpu = 0, first = 0; var at = new StringBuilder();
            foreach (FrameTiming f in _all)
            {
                if (first == 0) first = f.frameStartTimestamp;
                if (f.cpuFrameTime < 19) continue;
                n++; main += f.cpuMainThreadFrameTime; wait += f.cpuMainThreadPresentWaitTime; render += f.cpuRenderThreadFrameTime; gpu += f.gpuFrameTime;
                if (n <= 8) at.Append(((f.frameStartTimestamp - first) / (double)FrameTimingManager.GetCpuTimerFrequency()).ToString("0.00")).Append(' ');
            }
            if (n > 0) log.Append($"  {area}: {n}/{_all.Count} khung chậm, luồng chính {main / n:0.0}, chờ màn hình {wait / n:0.0}, luồng vẽ {render / n:0.0}, GPU {gpu / n:0.0} ms, lúc {at}\n");
            _all.Clear();
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(_dir);
            Application.runInBackground = true;
            GameFlow.SkipCutscenes = true;
            // thêm -vsync thì đo như người chơi thật (khóa theo màn hình), không thì thả hết tốc độ
            QualitySettings.vSyncCount = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-vsync") >= 0 ? 1 : 0;
            Application.targetFrameRate = -1;
            var log = new StringBuilder("khu\tnạp(s)\tkhung/giây\tkhung chậm nhất 1%(ms)\tkhung >20ms\tdọn rác\tlỗi\n");
            while (GameFlow.State != GameFlow.Mode.Title) yield return null;
            yield return new WaitForSecondsRealtime(1f);
            var seen = new HashSet<string>();
            var times = new List<float>(8192);
            int only = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-chi");
            foreach (GameFlow.TestStart t in GameFlow.TestStarts)
            {
                if (only > 0 && !System.Environment.GetCommandLineArgs()[only + 1].Contains(t.Area)) continue;
                if (!seen.Add(t.Area)) continue;
                int before = _errors;
                float at = Time.realtimeSinceStartup;
                GameFlow.StartAt(t);
                yield return null;
                while ((GameFlow.State != GameFlow.Mode.Playing || Area.Current == null || Area.Current.areaName != t.Area) && Time.realtimeSinceStartup - at < 30f) yield return null;
                float load = Time.realtimeSinceStartup - at;
                yield return new WaitForSecondsRealtime(2f);
                times.Clear();
                int gc = System.GC.CollectionCount(0), slow = 0;
                float end = Time.realtimeSinceStartup + 3f, sum = 0f;
                while (Time.realtimeSinceStartup < end) { if (Time.unscaledDeltaTime > 0.02f) slow++; Take(); times.Add(Time.unscaledDeltaTime); sum += Time.unscaledDeltaTime; yield return null; }
                gc = System.GC.CollectionCount(0) - gc;
                Slow(log, t.Area);
                times.Sort();
                ScreenCapture.CaptureScreenshot(Path.Combine(_dir, t.Area + ".png"));
                yield return new WaitForSecondsRealtime(0.3f);
                log.Append(t.Area).Append('\t').Append(load.ToString("0.0")).Append('\t').Append((times.Count / sum).ToString("0")).Append('\t')
                    .Append((times[Mathf.Clamp((int)(times.Count * 0.99f), 0, times.Count - 1)] * 1000f).ToString("0.0")).Append('\t').Append(slow).Append('\t').Append(gc).Append('\t').Append(_errors - before).Append('\n');
            }
            log.Append("lỗi ").Append(_errors).Append(' ').Append(_first).Append('\n').Append(SystemInfo.graphicsDeviceName).Append(' ').Append(Screen.width).Append('x').Append(Screen.height).Append('\n');
            File.WriteAllText(Path.Combine(_dir, "do.txt"), log.ToString());
            Application.Quit();
        }
    }
}
