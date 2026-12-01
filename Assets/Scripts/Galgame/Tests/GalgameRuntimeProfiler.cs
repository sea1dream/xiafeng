#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

namespace GalgameFramework.Editor
{
    /// <summary>
    /// Measures real Unity Profiler memory counters and normal-speed frame times across scenes,
    /// rapid CG/background switches, visual puzzles, gallery browsing, and asset unloading.
    /// </summary>
    public sealed class GalgameRuntimeProfiler : MonoBehaviour
    {
        private const string ArmedKey = "Xiafeng.Profiler.Armed";
        private const string OutputKey = "Xiafeng.Profiler.Output";

        [MenuItem("Galgame/Profile Runtime")]
        public static void RunBatch()
        {
            var folder = Environment.GetEnvironmentVariable("XIAFENG_PROFILER_OUTPUT");
            if (string.IsNullOrEmpty(folder)) folder = Path.Combine(Path.GetTempPath(), "XiafengProfiler-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(folder);
            SessionState.SetString(OutputKey, folder);
            SessionState.SetBool(ArmedKey, true);
            EditorSceneManager.OpenScene("Assets/Scenes/Cover.unity");
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void Register()
        {
            EditorApplication.update += TryStart;
        }

        private static void TryStart()
        {
            if (!SessionState.GetBool(ArmedKey, false) || !EditorApplication.isPlaying) return;
            SessionState.SetBool(ArmedKey, false);
            var go = new GameObject("GalgameRuntimeProfiler");
            DontDestroyOnLoad(go);
            go.AddComponent<GalgameRuntimeProfiler>();
        }

        private IEnumerator Start()
        {
            var outputDir = SessionState.GetString(OutputKey, Path.GetTempPath());
            GalgameSaveService.TestSaveDirectory = Path.Combine(outputDir, "saves");
            GalgameGalleryCatalog.PersistToPlayerPrefs = false;
            GalgameGalleryCatalog.ClearRuntimeOnlyUnlocks();
            var originalMusic = DataManager.Instance.SoundVolume;
            var originalSfx = DataManager.Instance.SfxVolume;
            DataManager.Instance.SoundVolume = 0f;
            DataManager.Instance.SfxVolume = 0f;
            Time.timeScale = 1f;

            var report = new List<string>
            {
                "Xiafeng Runtime Profiler Report",
                "Timestamp: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                "Unity: " + Application.unityVersion + " | Graphics: " + SystemInfo.graphicsDeviceName,
                ""
            };

            yield return SampleStage("1_Cover_ColdStart", 45, report);

            GalgameSession.StartNewGame();
            yield return new WaitForSecondsRealtime(0.4f);
            var story = FindAnyObjectByType<GalgameController>();
            story.TryJumpToLabel("classroom_investigate");
            yield return new WaitForSecondsRealtime(0.55f);
            yield return SampleStage("2_Classroom_Exploration", 45, report);

            // Rapidly open backgrounds, character expressions, and all curated CGs (simulating prolonged play)
            var stressLabels = new[] { "library_enter", "basement_enter", "playground_enter", "shop_enter", "corridor_enter", "gate_enter", "true_end", "forget_end" };
            var switchFrameTimes = new List<float>();
            foreach (var lbl in stressLabels)
            {
                var t0 = Time.realtimeSinceStartup;
                story.TryJumpToLabel(lbl);
                yield return null;
                switchFrameTimes.Add((Time.realtimeSinceStartup - t0) * 1000f);
                yield return new WaitForSecondsRealtime(0.15f);
            }
            foreach (var item in GalgameGalleryCatalog.CuratedCgs)
            {
                var t0 = Time.realtimeSinceStartup;
                story.stageView.ShowCg(item.key);
                yield return null;
                switchFrameTimes.Add((Time.realtimeSinceStartup - t0) * 1000f);
            }
            story.TryJumpToLabel("basement_input");
            yield return new WaitForSecondsRealtime(0.25f);
            story.TryJumpToLabel("corridor_input");
            yield return new WaitForSecondsRealtime(0.25f);
            yield return SampleStage("3_After_AllChapters_Puzzles_AllCGs", 60, report);

            // Transition to Campus Map & test Resources.UnloadUnusedAssets recovery
            story.TryJumpToLabel("shop_enter");
            yield return new WaitForSecondsRealtime(0.25f);
            story.OpenCampusMap();
            yield return null;
            yield return null;
            yield return SampleStage("4_CampusMap_BeforeUnload", 45, report);

            var op = Resources.UnloadUnusedAssets();
            while (!op.isDone) yield return null;
            GC.Collect();
            yield return null;
            yield return SampleStage("5_CampusMap_AfterUnloadUnusedAssets", 45, report);

            report.Add("Scene/CG switch spike ms: avg=" + switchFrameTimes.Average().ToString("F2")
                + " max=" + switchFrameTimes.Max().ToString("F2"));

            // Dump top 12 largest loaded Texture2D objects in runtime memory
            report.Add("");
            report.Add("Top 12 Loaded Texture2D Objects by Runtime Memory:");
            var textures = Resources.FindObjectsOfTypeAll<Texture2D>()
                .Select(t => new { t.name, t.width, t.height, format = t.format.ToString(), bytes = Profiler.GetRuntimeMemorySizeLong(t) })
                .OrderByDescending(x => x.bytes)
                .Take(12);
            foreach (var tex in textures)
            {
                report.Add($"  {tex.bytes / (1024f * 1024f),6:F2} MiB | {tex.width}x{tex.height} | {tex.format,-10} | {tex.name}");
            }

            var outPath = Path.Combine(outputDir, "profiler_report.txt");
            File.WriteAllText(outPath, string.Join("\n", report));
            Debug.Log("PROFILER RESULT: DONE " + outPath);

            GalgameGalleryCatalog.ClearRuntimeOnlyUnlocks();
            GalgameGalleryCatalog.PersistToPlayerPrefs = true;
            DataManager.Instance.SoundVolume = originalMusic;
            DataManager.Instance.SfxVolume = originalSfx;
            if (Application.isBatchMode || Environment.GetEnvironmentVariable("XIAFENG_EXIT_AFTER_VERIFICATION") == "1")
                EditorApplication.Exit(0);
            else
                EditorApplication.isPlaying = false;
        }

        private IEnumerator SampleStage(string stageName, int frames, List<string> report)
        {
            var deltas = new List<float>(frames);
            for (var i = 0; i < frames; i++)
            {
                deltas.Add(Time.unscaledDeltaTime * 1000f);
                yield return null;
            }
            deltas.Sort();
            var p50 = deltas[deltas.Count / 2];
            var p95 = deltas[Mathf.Min(deltas.Count - 1, Mathf.FloorToInt(deltas.Count * 0.95f))];
            var maxMs = deltas[deltas.Count - 1];

            var totalAlloc = Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);
            var totalRes = Profiler.GetTotalReservedMemoryLong() / (1024f * 1024f);
            var monoUsed = Profiler.GetMonoUsedSizeLong() / (1024f * 1024f);
            var gfxMem = Profiler.GetAllocatedMemoryForGraphicsDriver() / (1024f * 1024f);

            var texObjs = Resources.FindObjectsOfTypeAll<Texture2D>();
            var texMb = texObjs.Sum(t => Profiler.GetRuntimeMemorySizeLong(t)) / (1024f * 1024f);
            var audioObjs = Resources.FindObjectsOfTypeAll<AudioClip>();
            var audioMb = audioObjs.Sum(a => Profiler.GetRuntimeMemorySizeLong(a)) / (1024f * 1024f);
            var fontObjs = Resources.FindObjectsOfTypeAll<Font>();
            var fontMb = fontObjs.Sum(f => Profiler.GetRuntimeMemorySizeLong(f)) / (1024f * 1024f);

            report.Add($"[{stageName}]");
            report.Add($"  Memory (MiB): TotalAlloc={totalAlloc:F1}, TotalReserved={totalRes:F1}, MonoUsed={monoUsed:F1}, GfxDriver={gfxMem:F1}");
            report.Add($"  Assets (MiB): Textures={texMb:F1} ({texObjs.Length}), AudioClips={audioMb:F2} ({audioObjs.Length}), Fonts={fontMb:F2} ({fontObjs.Length})");
            report.Add($"  FrameTime(ms): p50={p50:F2} ({1000f / Mathf.Max(0.1f, p50):F0} FPS), p95={p95:F2}, max={maxMs:F2}");
        }
    }
}
#endif
