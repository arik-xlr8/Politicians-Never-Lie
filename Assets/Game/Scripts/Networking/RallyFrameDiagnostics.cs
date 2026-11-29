#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;

// Local, opt-in counters. No profiler recording, forced collection, network data or logs.
public sealed class RallyFrameDiagnostics
{
    public int Frames { get; private set; }
    public int Spikes { get; private set; }
    public double Seconds { get; private set; }
    public double PeakMs { get; private set; }
    public double MeanMs => Frames == 0 ? 0 : Seconds * 1000 / Frames;
    public double FPS => Seconds <= 0 ? 0 : Frames / Seconds;
    public string Display { get; private set; } = "Collecting frame samples...";
    private double nextRefresh;

    public void Reset()
    {
        Frames = Spikes = 0; Seconds = PeakMs = nextRefresh = 0;
        Display = "Collecting frame samples...";
    }
    public void Sample(double seconds)
    {
        if (seconds <= 0 || double.IsNaN(seconds) || double.IsInfinity(seconds)) return;
        Frames++; Seconds += seconds;
        PeakMs = Math.Max(PeakMs, seconds * 1000);
        if (seconds > 1.0 / 30) Spikes++;
        if (Seconds < nextRefresh) return;
        nextRefresh = Seconds + .5;
        Display = string.Format("{0:F1} FPS  |  Average {1:F2} ms  |  Peak {2:F2} ms\nSpikes >33.33 ms: {3}  |  Sample: {4:F1}s / {5} frames\nManaged memory: {6:F1} MiB", 
            FPS, MeanMs, PeakMs, Spikes, Seconds, Frames, GC.GetTotalMemory(false) / 1048576.0);
    }
}
#endif
