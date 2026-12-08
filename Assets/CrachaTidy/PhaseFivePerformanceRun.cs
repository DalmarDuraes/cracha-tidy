using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Unity.Profiling;
using UnityEngine;

public sealed class PhaseFivePerformanceRun : MonoBehaviour
{
    private static readonly Vector3[] Route =
    {
        new(0, .05f, -2.4f), new(2f, .05f, -1), new(6.5f, .05f, -1), new(11, .05f, -1),
        new(15.7f, .05f, -1), new(20.6f, .05f, -1), new(22.55f, .05f, 2.8f),
        new(22.55f, .05f, 5.15f), new(23.1f, .05f, 6.7f), new(22.55f, .05f, 5.15f),
        new(22.55f, .05f, 2.8f), new(22.55f, .05f, -1), new(18, .05f, -1), new(11, .05f, -1),
        new(4.5f, .05f, -1), new(1.45f, .05f, -2.8f), new(1.45f, .05f, -5.2f),
        new(.55f, .05f, -6.7f), new(1.45f, .05f, -5.2f), new(1.45f, .05f, -2.8f)
    };
    private readonly List<float> frames = new(36000);
    private readonly List<float> gpuFrames = new(36000);
    private readonly List<float> cpuFrames = new(36000);
    private readonly FrameTiming[] timings = new FrameTiming[1];
    private readonly CounterSamples drawSamples = new();
    private readonly CounterSamples passSamples = new();
    private PrototypeArchive archive;
    private PrototypePlayer player;
    private PrototypeRoomVisibility rooms;
    private PrototypePile[] piles;
    private int nextPile;
    private float elapsed;
    private float nextAction = 4;
    private float duration = 600;
    private int maxDetailed;
    private long totalGc;
    private long peakUsed;
    private long initialUsed;
    private int returns;
    private bool occlusionEnabled;
    private string outputPath;
    private ProfilerRecorder draws, passes, gc, used;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void StartIfRequested()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-badgePhase5Profile");
        if (index < 0 || index + 1 >= args.Length)
            return;
        var probe = new GameObject("Phase 5 standalone profiling").AddComponent<PhaseFivePerformanceRun>();
        probe.outputPath = args[index + 1];
        if (index + 2 < args.Length && float.TryParse(args[index + 2], NumberStyles.Float, CultureInfo.InvariantCulture, out float time))
            probe.duration = Mathf.Max(10, time);
    }

    private void Start()
    {
        archive = FindFirstObjectByType<PrototypeArchive>();
        player = FindFirstObjectByType<PrototypePlayer>();
        rooms = FindFirstObjectByType<PrototypeRoomVisibility>();
        piles = FindObjectsByType<PrototypePile>(FindObjectsSortMode.None);
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        occlusionEnabled = Array.IndexOf(Environment.GetCommandLineArgs(), "-badgeNoOcclusion") < 0;
        if (Camera.main != null)
            Camera.main.useOcclusionCulling = occlusionEnabled;
        Application.runInBackground = true;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 120;
        draws = Open(ProfilerCategory.Render, "Draw Calls Count");
        passes = Open(ProfilerCategory.Render, "SetPass Calls Count");
        gc = Open(ProfilerCategory.Memory, "GC Allocated In Frame");
        used = Open(ProfilerCategory.Memory, "Total Used Memory");
    }

    private void Update()
    {
        if (player == null || archive == null)
            return;

        if (elapsed == 0)
        {
            archive.Roster.TryConfirm("Alex Costa", 1, BadgeRosterTitle(), out _);
            archive.ApplyRoster();
            player.BeginPerformanceRoute();
        }

        elapsed += Time.unscaledDeltaTime;
        float section = elapsed / 3.1f;
        int segment = Mathf.FloorToInt(section) % Route.Length;
        Vector3 from = Route[segment], to = Route[(segment + 1) % Route.Length];
        player.transform.SetPositionAndRotation(Vector3.Lerp(from, to, section % 1f),
            Quaternion.LookRotation(to - from, Vector3.up));
        player.SetPerformanceLookPitch(Mathf.Abs(player.transform.position.z) > 4.8f ? 24f : 9f);

        if (elapsed >= nextAction)
        {
            nextAction += .8f;
            var pile = piles[nextPile++ % piles.Length];
            pile.SearchSurface();
            var cards = pile.GetComponentsInChildren<PrototypeBadge>();
            int countThisPass = 0;
            foreach (var card in cards)
            {
                if (countThisPass == 3 || card.Identity.kind != CrachaTidy.BadgeKind.Employee)
                    continue;
                archive.TakeFromSource(card);
                if (archive.ReturnEmployeeBadge(card))
                    returns++;
                archive.RecycleBadge(card);
                countThisPass++;
            }
        }

        FrameTimingManager.CaptureFrameTimings();
        if (elapsed > 3)
        {
            frames.Add(Time.unscaledDeltaTime * 1000f);
            if (FrameTimingManager.GetLatestTimings(1, timings) != 0)
            {
                if (timings[0].gpuFrameTime > 0)
                    gpuFrames.Add((float)timings[0].gpuFrameTime);
                if (timings[0].cpuFrameTime > 0)
                    cpuFrames.Add((float)timings[0].cpuFrameTime);
            }
            if (draws.Valid) drawSamples.Record(draws.LastValue);
            if (passes.Valid) passSamples.Record(passes.LastValue);
            if (gc.Valid) totalGc += gc.LastValue;
            if (used.Valid)
            {
                if (initialUsed == 0) initialUsed = used.LastValue;
                peakUsed = Math.Max(peakUsed, used.LastValue);
            }
            if (rooms != null) maxDetailed = Mathf.Max(maxDetailed, rooms.DetailedCardCount);
        }

        if (elapsed >= duration)
            Finish();
    }

    private void Finish()
    {
        frames.Sort();
        gpuFrames.Sort();
        cpuFrames.Sort();
        string report =
            $"records={archive.Roster.Count}\nseconds={elapsed:F2}\nresolution={Screen.width}x{Screen.height}\nocclusion={occlusionEnabled}\n" +
            $"gpu={SystemInfo.graphicsDeviceName}\ncpu={SystemInfo.processorType}\n" +
            $"frames={frames.Count}\nframe_ms_p95={Percentile(frames):F3}\ncpu_ms_p95={Percentile(cpuFrames):F3}\ngpu_ms_p95={Percentile(gpuFrames):F3}\n" +
            $"max_draws={drawSamples.PeakPerFrame}\nmax_setpass={passSamples.PeakPerFrame}\n" +
            $"draw_counter_mode={drawSamples.Mode}\nsetpass_counter_mode={passSamples.Mode}\n" +
            $"gc_bytes_total={(gc.Valid ? totalGc : -1)}\npeak_used_bytes={(used.Valid ? peakUsed : -1)}\n" +
            $"peak_growth_bytes={(used.Valid ? peakUsed - initialUsed : -1)}\nmax_detailed_faces={maxDetailed}\nreturned={returns}\n";
        File.WriteAllText(outputPath, report);
        Debug.Log(report);
        enabled = false;
        Application.Quit();
    }

    private static string BadgeRosterTitle() => CrachaTidy.BadgeRoster.DefaultPlayerTitle;
    private static float Percentile(List<float> values) =>
        values.Count == 0 ? -1 : values[Mathf.Clamp(Mathf.CeilToInt(values.Count * .95f) - 1, 0, values.Count - 1)];

    private static ProfilerRecorder Open(ProfilerCategory category, string counter)
    {
        try { return ProfilerRecorder.StartNew(category, counter, 1,
            ProfilerRecorderOptions.StartImmediately | ProfilerRecorderOptions.WrapAroundWhenCapacityReached); }
        catch (ArgumentException) { return default; }
    }

    private sealed class CounterSamples
    {
        private long first, previous, peak, peakDelta;
        private int count, increases, decreases;

        // Some standalone rendering counters increase monotonically instead of resetting each frame.
        private bool IsCumulative => count > 60 && decreases == 0 && increases > count / 2 &&
            previous > Math.Max(first * 2, 1000);
        public string Mode => count == 0 ? "unavailable" : IsCumulative ? "frame delta" : "per frame";
        public long PeakPerFrame => count == 0 ? -1 : IsCumulative ? peakDelta : peak;

        public void Record(long value)
        {
            if (count == 0)
                first = value;
            else
            {
                long delta = value - previous;
                if (delta < 0) decreases++;
                if (delta > 0) increases++;
                peakDelta = Math.Max(peakDelta, delta);
            }
            count++;
            previous = value;
            peak = Math.Max(peak, value);
        }
    }

    private void OnDestroy()
    {
        draws.Dispose(); passes.Dispose(); gc.Dispose(); used.Dispose();
    }
}
