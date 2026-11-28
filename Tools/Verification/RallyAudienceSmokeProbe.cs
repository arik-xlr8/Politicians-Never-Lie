using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using Fusion.Statistics;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// ISOLATED PROJECT ONLY. Runs alongside Task 5's real-Ollama rally driver.
[DefaultExecutionOrder(10000)]
public sealed class RallyAudienceSmokeProbe : SimulationBehaviour, IAfterUpdate
{
    private MatchController match;
    private NetworkRunner testRunner;
    private string path;
    private bool done, hooked, captured;
    private int seenFinals, seenSegments, renderedSamples, timingSamples, lastTick;
    private double renderTotal, renderMax, gpuTotal, cpuTotal, outBytes, inBytes, networkSeconds;
    private readonly FrameTiming[] timings = new FrameTiming[1];
    private Camera captureCamera;
    private RenderTexture captureTexture;
    private bool wantCapture;
    private readonly UniversalRenderPipeline.SingleCameraRequest renderRequest = new UniversalRenderPipeline.SingleCameraRequest();
    private double offscreenCpuTotal, offscreenCpuMax;
    private int offscreenFrames;
    private readonly Dictionary<int, int[]> previousIdeologies = new Dictionary<int, int[]>();
    private readonly Dictionary<int, double[]> expectedOverall = new Dictionary<int, double[]>();
    private readonly HashSet<int> completed = new HashSet<int>();
    private static string Arg(string name) { var args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, name); return i < 0 ? null : args[i + 1]; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    { if (Arg("-task5Role") != null) new GameObject("Task 6 isolated verification").AddComponent<RallyAudienceSmokeProbe>(); }
    private void Start() { path = Arg("-task5Output") + ".audience.txt"; Application.runInBackground = true; Application.targetFrameRate = 60; QualitySettings.vSyncCount = 0; RenderPipelineManager.endCameraRendering += Capture; }
    private void Require(bool value, string message) { if (!value) throw new Exception(message); }
    private void Write(object value) => File.AppendAllText(path, value + "\n");
    private RallyAudienceState State() => (RallyAudienceState)typeof(MatchController).GetField("audienceState", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(match);
    private void Update()
    {
        if (done) return;
        try { Check(); } catch (Exception error) { done = true; Write("FAIL " + error); Application.Quit(1); }
    }
    private void Check()
    {
        if (testRunner == null)
        {
            testRunner = FindFirstObjectByType<NetworkRunner>();
            if (testRunner == null || !testRunner.IsRunning) { testRunner = null; return; }
            testRunner.AddGlobal(this);
        }
        if (match == null) match = testRunner.GetAllBehaviours<MatchController>().FirstOrDefault();
        if (match == null || !match.IsUsable || !match.CitiesGenerated) return;
        // Hidden Windows swapchains can return black screenshots. Render each
        // actual local FPS camera to an offscreen target for verifiable GPU work.
        if (captureTexture == null && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null &&
            testRunner.TryGetPlayerObject(testRunner.LocalPlayer, out var localAvatar) && localAvatar != null)
        {
            captureCamera = localAvatar.GetComponent<RallyPlayer>().ViewCamera;
            captureTexture = new RenderTexture(1280, 720, 24) { name = "TEST ONLY offscreen FPS capture" };
            captureTexture.Create(); captureCamera.targetTexture = captureTexture;
        }
        var renderer = match.GetComponent<RallyCrowdRenderer>();
        Require(renderer != null, "Crowd presenter missing.");
        if (match.Phase != MatchPhase.Cancelled && match.CurrentSpeechIndex >= 0) Require(renderer.VisibleSpectators == 100, "Not exactly 100 spectators.");
        if (!match.HasStateAuthority) Require(State() == null, "Secret NPC state exists on client.");
        if (match.HasStateAuthority && !hooked)
        {
            hooked = true;
            match.Evaluator.SegmentEvaluated += OnSegment;
            match.Evaluator.FinalEvaluated += OnFinal;
        }
        if (match.Phase == MatchPhase.RallySpeech || match.Phase == MatchPhase.AwaitingFinalEvaluation)
        {
            if (renderer.LastRenderCpuMs > 0) { renderedSamples++; renderTotal += renderer.LastRenderCpuMs; renderMax = Math.Max(renderMax, renderer.LastRenderCpuMs); }
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timings) > 0 && timings[0].gpuFrameTime > 0)
            { timingSamples++; gpuTotal += timings[0].gpuFrameTime; cpuTotal += timings[0].cpuFrameTime; }
            if (!captured && match.AudienceVisuals.Any(v => (v & 3) != 0) && captureTexture != null) wantCapture = true;
        }
        foreach (var receipt in match.OwnDonationReceipts)
        {
            var owner = receipt.Speech % 2 == 0 ? match.FirstSpeaker : match.FirstSpeaker == match.PlayerOne ? match.PlayerTwo : match.PlayerOne;
            Require(owner == testRunner.LocalPlayer && receipt.Earned >= 0 && receipt.Earned <= 1000, "Opponent donation leaked / invalid award.");
        }
        Require(match.OwnDonationReceipts.Sum(r => r.Earned) == match.OwnPartyCredits, "Private balance/receipts mismatch.");
        bool shortRun = Arg("-task5Mode") == "short";
        bool checkpoint = shortRun ? match.Phase == MatchPhase.RoleTransition && match.CurrentSpeechIndex == 1 &&
            match.OwnDonationReceipts.Count == (testRunner.LocalPlayer == match.FirstSpeaker ? 1 : 0) :
            match.Phase == MatchPhase.RallyComplete && match.OwnDonationReceipts.Count == 3;
        if (checkpoint)
        {
            if (!shortRun) Require(match.FirstOverall.CompletedSpeeches == 3 && match.SecondOverall.CompletedSpeeches == 3, "Public stage completion totals.");
            if (match.HasStateAuthority && !shortRun)
            {
                var state = State(); var votes = state.LockedVotes;
                Require(votes != null && votes.FirstNPCs + votes.SecondNPCs == 100 && votes.FirstVotes + votes.SecondVotes == state.City.Voters, "No locked electorate.");
                Require(seenFinals == 6 && seenSegments == 20, "Audience consumed wrong result counts.");
                for (int p = 0; p < 2; p++) Require(state.Recipients(p) <= 10, "Counter city cap exceeded.");
                // Test evidence is local only, never display this secret snapshot to players.
                Write("HOST_ONLY_SNAPSHOT " + JsonConvert.SerializeObject(new { votes.CityId, votes.Population, votes.FirstNPCs, votes.SecondNPCs,
                    votes.FirstVotes, votes.SecondVotes, recipients0 = state.Recipients(0), recipients1 = state.Recipients(1) }));
            }
            Write("PERFORMANCE " + JsonConvert.SerializeObject(new { renderedSamples, renderMeanMs = renderedSamples == 0 ? 0 : renderTotal / renderedSamples,
                renderMaxMs = renderMax, timingSamples, gpuMeanMs = timingSamples == 0 ? 0 : gpuTotal / timingSamples,
                frameCpuMeanMs = timingSamples == 0 ? 0 : cpuTotal / timingSamples, networkSeconds, outBytes, inBytes,
                outBytesPerSecond = networkSeconds <= 0 ? 0 : outBytes / networkSeconds, inBytesPerSecond = networkSeconds <= 0 ? 0 : inBytes / networkSeconds,
                visualChanges = match.AudienceVisualChanges, graphics = SystemInfo.graphicsDeviceType.ToString(), device = SystemInfo.graphicsDeviceName }));
            Write("OFFSCREEN " + JsonConvert.SerializeObject(new { offscreenFrames, captured,
                submitMeanMs = offscreenFrames == 0 ? 0 : offscreenCpuTotal / offscreenFrames, submitMaxMs = offscreenCpuMax }));
            Write(shortRun ? "PASS SHORT 100 NPCs, host-only secrets, own receipt, real result reaction and offscreen rendering probe." :
                "PASS 100 NPCs, host-only secrets, own receipts, real result reactions, Overall, donations, locked city, cap."); done = true;
        }
    }
    private void OnSegment(RallyEvaluationRecord record)
    {
        if (record.Result == null) return;
        seenSegments++;
        Write("REAL_SEGMENT " + JsonConvert.SerializeObject(new { record.Identity.player, record.Identity.role, record.Identity.speech,
            record.Identity.segment, record.Result.Quality, record.Result.Ideologies, cpuMs = match.LastAudienceCalculationMs,
            visualHash = string.Join("", Enumerable.Range(0, 100).Select(i => match.AudienceVisuals[i].ToString())) }));
    }
    private void OnFinal(RallyEvaluationRecord record)
    {
        if (record.Identity.role != "Speaker" || record.Result == null) return;
        try
        {
            int p = record.Identity.player == match.PlayerOne.PlayerId ? 0 : 1;
            Require(completed.Add(record.Identity.speech), "Repeated stage final contribution.");
            if (!expectedOverall.TryGetValue(p, out var expected)) expectedOverall[p] = expected = record.Result.Ideologies.Select(x => (double)x).ToArray();
            else for (int a = 0; a < 6; a++) expected[a] = .8 * expected[a] + .2 * record.Result.Ideologies[a];
            var state = State();
            for (int a = 0; a < 6; a++) Require(Math.Abs(state.Overall(p, a) - expected[a]) < .0001, "Real Overall differs from 80/20.");
            Require(state.CompleteStage(record.Identity.speech, p, record.Result) == null, "Duplicate real donation awarded.");
            seenFinals++;
            Write("REAL_STAGE_FINAL " + JsonConvert.SerializeObject(new { record.Identity.player, record.Identity.speech, record.Result.Quality,
                overall = expected, balance = state.Balance(p), record.ReusedSegment }));
        }
        catch (Exception error) { done = true; Write("FAIL " + error); Application.Quit(1); }
    }
    public void AfterUpdate()
    {
        if (done || testRunner == null || match == null || !match.IsUsable || !match.CitiesGenerated) return;
        if (testRunner.TryGetFusionStatistics(out var stats))
        {
            if (stats.SimulationSnapshot.Stats.TryGetValue(FusionStatType.OutBandwidth, out var outgoing)) outBytes += outgoing;
            if (stats.SimulationSnapshot.Stats.TryGetValue(FusionStatType.InBandwidth, out var incoming)) inBytes += incoming;
            networkSeconds += Time.unscaledDeltaTime;
        }
    }
    private void LateUpdate()
    {
        if (done || captureCamera == null || captureTexture == null || match == null || !match.IsUsable) return;
        renderRequest.destination = captureTexture;
        if (!RenderPipeline.SupportsRenderRequest(captureCamera, renderRequest)) return;
        long began = System.Diagnostics.Stopwatch.GetTimestamp();
        RenderPipeline.SubmitRenderRequest(captureCamera, renderRequest);
        double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - began) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        offscreenFrames++; offscreenCpuTotal += ms; offscreenCpuMax = Math.Max(offscreenCpuMax, ms);
    }
    private void Capture(ScriptableRenderContext context, Camera camera)
    {
        if (!wantCapture || captured || camera != captureCamera || captureTexture == null) return;
        var prior = RenderTexture.active; RenderTexture.active = captureTexture;
        var image = new Texture2D(captureTexture.width, captureTexture.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, captureTexture.width, captureTexture.height), 0, 0); image.Apply();
        File.WriteAllBytes(path + ".png", image.EncodeToPNG()); Destroy(image); RenderTexture.active = prior;
        captured = true; wantCapture = false; Write("OFFSCREEN_FPS_FRAME_CAPTURED");
    }
    private void OnDestroy()
    {
        RenderPipelineManager.endCameraRendering -= Capture;
        if (captureCamera != null) captureCamera.targetTexture = null;
        if (captureTexture != null) { captureTexture.Release(); Destroy(captureTexture); }
    }
}
