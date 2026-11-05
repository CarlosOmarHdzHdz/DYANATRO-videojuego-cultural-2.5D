using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

// Same scene and samples before/after; CPU generation slices are not Windows FPS.
[InitializeOnLoad]
public static class XunjuuExplorationStreamingValidation
{
    const string Flag = "Xunjuu.ExplorationStreamingValidation";
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    [Serializable] sealed class Result
    {
        public string label;
        public int samples, slices, activePatches, cachedPatches, builtPatches, cacheHits, evictedPatches;
        public double totalBuildMs, maxBuildSliceMs, meanBuildMs, allocatedBytes, pathQueryMs;
        public bool sharedMeshSurvived, pathReservationsMatch;
    }
    static XunjuuExplorationStreamingValidation() { EditorApplication.playModeStateChanged += Changed; }
    public static void Run()
    {
        SessionState.SetBool(Flag, true);
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Flag, false)) Test();
        if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(Flag + ".done", false))
        {
            SessionState.SetBool(Flag + ".done", false);
            if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetInt(Flag + ".code", 1));
        }
    }
    static int Metric(object target, string name)
        => (int)(target.GetType().GetProperty(name)?.GetValue(target) ?? 0);
    static void Place(PlayerController actor, Rigidbody body, Vector3 target)
    {
        body.position = target; actor.transform.position = target;
        Physics.SyncTransforms();
    }
    static bool LinearOnPath(Vector3 p, float margin)
    {
        if (Mathf.Abs(p.x - XunjuuSettlementPlan.MainPathAt(p.z).x) < XunjuuSettlementPlan.MainPathHalfWidth(p.z) + .8f + margin) return true;
        foreach (var access in XunjuuSettlementPlan.Accesses)
            if (XunjuuSettlementPlan.AccessDistance(p, access) < access.width * 1.2f + .25f + margin) return true;
        return false;
    }
    static async Task WaitForCoverage(XunjuuMeadowDressing meadow, Vector3 position)
    {
        var chunks = (Dictionary<Vector2Int, GameObject>)typeof(XunjuuMeadowDressing).GetField("chunks", Private).GetValue(meadow);
        var center = new Vector2Int(Mathf.FloorToInt(position.x / 20), Mathf.FloorToInt(position.z / 20));
        for (int attempt = 0; attempt < 2000; attempt++)
        {
            bool ready = true;
            for (int x = -4; x <= 4 && ready; x++) for (int z = -4; z <= 4; z++)
                if (!chunks.TryGetValue(center + new Vector2Int(x, z), out var root) || root == null || !root.activeSelf) { ready = false; break; }
            if (ready) return;
            await Task.Delay(20);
        }
        throw new Exception("Vegetation did not cover the required 180 m exploration area.");
    }
    static async void Test()
    {
        SessionState.SetBool(Flag, false);
        int code = 1;
        var baseline = Array.IndexOf(Environment.GetCommandLineArgs(), "-vegetationBaseline") >= 0;
        var result = new Result { label = baseline ? "before" : "after", pathReservationsMatch = true };
        try
        {
            await Task.Delay(500);
            var director = UnityEngine.Object.FindFirstObjectByType<DyanatroGameDirector>();
            if (director != null) { director.StopAllCoroutines(); director.enabled = false; }
            var actor = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            actor.enabled = false;
            var body = actor.GetComponent<Rigidbody>(); body.isKinematic = true;
            Time.timeScale = 1;
            XunjuuMeadowDressing meadow = null;
            for (int i = 0; i < 1200 && meadow == null; i++)
            { meadow = UnityEngine.Object.FindFirstObjectByType<XunjuuMeadowDressing>(); if (meadow == null) await Task.Delay(25); }
            if (meadow == null) throw new Exception("Missing meadow streaming component.");
            await WaitForCoverage(meadow, actor.transform.position);
            var initial = actor.transform.position;
            if (!baseline)
            {
                foreach (int step in new[] { 1, 2, 3 })
                { var target = initial + Vector3.right * (step * 20); Place(actor,body,target); await WaitForCoverage(meadow,target); }
                int builtBeforeReturn = Metric(meadow, "BuiltPatchCount");
                foreach (int step in new[] { 2, 1, 0 })
                { var target = initial + Vector3.right * (step * 20); Place(actor,body,target); await WaitForCoverage(meadow,target); }
                if (Metric(meadow, "BuiltPatchCount") != builtBeforeReturn) throw new Exception("Nearby backtracking rebuilt cached vegetation.");
                int stationary = Metric(meadow, "BuiltPatchCount");
                await Task.Delay(500);
                if (Metric(meadow, "BuiltPatchCount") != stationary) throw new Exception("Stationary vegetation was regenerated.");
                Time.timeScale = 0;
                Vector3 pausedTarget = initial + new Vector3(-60,0,-60);
                Place(actor,body,pausedTarget);
                await Task.Delay(200);
                if (Metric(meadow, "BuiltPatchCount") != stationary) throw new Exception("Paused exploration generated vegetation.");
                Time.timeScale = 1;
                await WaitForCoverage(meadow, pausedTarget);
                foreach (var corner in new[] { new Vector2Int(3,-3), new Vector2Int(3,3), new Vector2Int(-3,3), Vector2Int.zero })
                {
                    var target = initial + new Vector3(corner.x*20,0,corner.y*20);
                    Place(actor,body,target); await WaitForCoverage(meadow,target);
                }
                if (Metric(meadow, "CachedPatchCount") > 160) throw new Exception("Vegetation cache exceeds its memory bound.");
                if (Metric(meadow,"EvictedPatchCount") == 0) throw new Exception("Stress route did not exercise cache eviction.");
                Place(actor,body,initial);
                await WaitForCoverage(meadow, initial);
            }
            result.activePatches = meadow.PatchCount;
            result.cachedPatches = Metric(meadow, "CachedPatchCount");
            result.builtPatches = Metric(meadow, "BuiltPatchCount");
            result.cacheHits = Metric(meadow, "CacheHitCount");
            result.evictedPatches = Metric(meadow,"EvictedPatchCount");
            meadow.StopAllCoroutines();
            var random = new System.Random(1105);
            var points = new Vector3[2048];
            for (int i = 0; i < points.Length; i++) points[i] = initial + new Vector3((float)random.NextDouble() * 460 - 230, 0, (float)random.NextDouble() * 460 - 230);
            foreach (float margin in new[] { 0f, .6f, 2f, 6f }) foreach (var p in points)
                if (XunjuuSettlementPlan.OnPath(p, margin) != LinearOnPath(p, margin)) result.pathReservationsMatch = false;
            var timer = Stopwatch.StartNew();
            for (int repeat = 0; repeat < 3; repeat++) foreach (var p in points) XunjuuSettlementPlan.OnPath(p, .6f);
            result.pathQueryMs = timer.Elapsed.TotalMilliseconds;
            var build = typeof(XunjuuMeadowDressing).GetMethod("BuildPatch", Private);
            var center = new Vector2Int(Mathf.FloorToInt(initial.x / 20), Mathf.FloorToInt(initial.z / 20));
            for (int sample = 0; sample < 6; sample++)
            {
                long allocationStart = GC.GetAllocatedBytesForCurrentThread();
                timer.Restart();
                object returned = build.Invoke(meadow, new object[] { center + new Vector2Int(sample % 3 + 1, sample / 3 + 1) });
                double elapsed = timer.Elapsed.TotalMilliseconds;
                result.allocatedBytes += GC.GetAllocatedBytesForCurrentThread() - allocationStart;
                result.maxBuildSliceMs = Math.Max(result.maxBuildSliceMs, elapsed);
                result.totalBuildMs += elapsed; result.slices++;
                if (returned is IEnumerator routine)
                {
                    bool running;
                    do
                    {
                        allocationStart = GC.GetAllocatedBytesForCurrentThread(); timer.Restart();
                        running = routine.MoveNext(); elapsed = timer.Elapsed.TotalMilliseconds;
                        result.allocatedBytes += GC.GetAllocatedBytesForCurrentThread() - allocationStart;
                        result.maxBuildSliceMs = Math.Max(result.maxBuildSliceMs, elapsed);
                        result.totalBuildMs += elapsed; result.slices++;
                        if (running) await Task.Delay(1);
                    } while (running);
                    (routine as IDisposable)?.Dispose();
                }
                result.samples++;
            }
            result.meanBuildMs = result.totalBuildMs / result.samples;
            // Retiring a procedural chunk must never destroy the shared prop mesh.
            Mesh shared = XunjuuArtMeshes.Get("Arbusto");
            var probe = new GameObject("OwnershipProbe", typeof(MeshFilter));
            probe.GetComponent<MeshFilter>().sharedMesh = new Mesh { name = "OwnedProbeMesh" };
            XunjuuArtMeshes.Create("Arbusto", probe.transform);
            typeof(XunjuuMeadowDressing).GetMethod("ReleasePatch", Private).Invoke(meadow, new object[] { probe });
            await Task.Delay(100);
            result.sharedMeshSurvived = shared != null;
            if (!result.pathReservationsMatch || (!baseline && !result.sharedMeshSurvived)) throw new Exception("Path reservation or mesh ownership regression.");
            Directory.CreateDirectory("output/exploration-streaming-20261105");
            File.WriteAllText("output/exploration-streaming-20261105/" + result.label + ".json", JsonUtility.ToJson(result, true));
            Debug.Log("[EXPLORATION STREAMING PASS] " + JsonUtility.ToJson(result));
            code = 0;
        }
        catch (Exception e) { Debug.LogException(e); }
        finally
        {
            Time.timeScale = 1;
            SessionState.SetInt(Flag + ".code", code); SessionState.SetBool(Flag + ".done", true);
            EditorApplication.ExitPlaymode();
        }
    }
}
