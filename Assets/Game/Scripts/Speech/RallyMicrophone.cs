using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Fusion;
using UnityEngine;
using UnityEngine.Networking;

// Exactly one local recorder on the launcher, never one per remote avatar.
public sealed class RallyMicrophone : MonoBehaviour
{
    private FusionLauncher launcher;
    private MatchController match;
    private RallyEvaluationTicket ticket;
    private string session, device, selectedDevice, endpoint;
    private AudioClip clip;
    private float[] samples;
    private int rate, channels, lastPosition, captureStartMs, queued, submitted;
    private bool windowStarted, captureStopped, sealedStream, requestRunning, readyCue;
    private float openingAt, nextHealth;
    private TranscriptRole role;
    private TranscriptStatus failure;
    private UnityWebRequest activeRequest;
    private byte[] activeWav;
    private readonly Queue<Job> jobs = new Queue<Job>();
    private readonly List<TranscriptAudio.ConfirmedWord> wordHistory = new List<TranscriptAudio.ConfirmedWord>();
    private sealed class Job { public byte[] Wav; public int Index, EndMs, AudioStartMs; }
    public string CaptureStatus { get; private set; } = "Not recording";
    public string ServiceStatus { get; private set; } = "Checking local STT service";
    public string LatestConfirmed { get; private set; } = "";
    public string LastError { get; private set; } = "";
    public float LastLatency { get; private set; }
    public int SegmentIndex => queued;
    public bool IsCapturing => clip != null && !captureStopped;
    public string SelectedDevice => selectedDevice;
    public string SelectedMicrophone => selectedDevice ?? "Windows default";
    public void CycleMicrophone()
    {
        if (windowStarted) return;
        var names = Microphone.devices;
        int i = Array.IndexOf(names, selectedDevice);
        selectedDevice = i + 1 < names.Length ? names[i + 1] : null;
    }
    private bool suppressMicrophone;

    private IEnumerator Start()
    {
        launcher = GetComponent<FusionLauncher>();
        string[] args = Environment.GetCommandLineArgs();
        suppressMicrophone = args.Contains("-rallyNoMicrophone");
        int micArg = Array.IndexOf(args, "-rallyMicrophone");
        selectedDevice = micArg >= 0 && micArg + 1 < args.Length ? args[micArg + 1] : null;
        endpoint = Environment.GetEnvironmentVariable("PNL_STT_URL") ?? "http://127.0.0.1:8765";
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) || !uri.IsLoopback || uri.Scheme != "http")
        { endpoint = "http://127.0.0.1:8765"; LastError = "STT endpoint must be local loopback HTTP."; }
        endpoint = endpoint.TrimEnd('/');
        // Permission/model checks occur before recording. No microphone is opened in Lobby.
        if (!suppressMicrophone && !Application.HasUserAuthorization(UserAuthorization.Microphone))
            yield return Application.RequestUserAuthorization(UserAuthorization.Microphone);
    }

    private void Update()
    {
        if (launcher == null || endpoint == null) return;
        var current = launcher.ActiveMatch;
        if (current != match)
        {
            StopCaptureAndDiscard(); match = current;
        }
        if (match == null || !match.IsUsable || match.Phase == MatchPhase.Cancelled)
        { if (windowStarted) StopCaptureAndDiscard(); CheckHealth(); return; }
        if (match.InVictory || match.Phase == MatchPhase.ElectionNightComplete) { StopCaptureAndDiscard(); return; }
        if (windowStarted && (match.CaptureTicket.CityIndex != ticket.CityIndex || match.CaptureTicket.SpeechIndex != ticket.SpeechIndex || match.CaptureTicket.StartTick != ticket.StartTick ||
            !match.CapturePhaseActive))
            StopCaptureAndDiscard();
        if (match.LocalCaptureWindowOpen && !windowStarted) BeginCapture();
        if (windowStarted)
        {
            try
            {
                if (!match.LocalCaptureWindowOpen && !captureStopped) StopHardware();
                if (IsCapturing)
                {
                    int position = Microphone.GetPosition(device);
                    if (position > lastPosition) lastPosition = position;
                    if (!readyCue && lastPosition > 0)
                    {
                        // Map sample zero using the first observed sample clock;
                        // device startup latency must not shift all words earlier.
                        int observedMs = (int)Math.Round((match.Runner.Tick.Raw - ticket.StartTick) * 1000.0 / match.Runner.TickRate);
                        captureStartMs = Math.Max(captureStartMs, observedMs - lastPosition * 1000 / rate);
                        readyCue = true; CaptureStatus = "MIC LIVE — speak now";
                    }
                    if (!readyCue && Time.realtimeSinceStartup - openingAt > 2)
                        Fail(TranscriptStatus.MicrophoneFailed, "Microphone produced no samples. Check Windows privacy/input settings.");
                    else if (readyCue && !Microphone.IsRecording(device))
                        Fail(TranscriptStatus.MicrophoneFailed, "Microphone disconnected or stopped unexpectedly.");
                    if (IsCapturing && queued < 4 && captureStartMs + lastPosition * 1000 / rate >= (queued + 1) * 15000 + 1000)
                        QueueSegment((queued + 1) * 15000);
                }
                if (captureStopped && match.CaptureAwaitingEvaluation)
                {
                    if (failure == TranscriptStatus.Pending)
                        while (queued < (match.CaptureDurationMs + 14999) / 15000)
                            QueueSegment(Math.Min((queued + 1) * 15000, match.CaptureDurationMs));
                    ReleaseClip();
                    if (!requestRunning && jobs.Count == 0 && !sealedStream)
                    {
                        match.SealLocalTranscript(ticket, session, submitted,
                            failure == TranscriptStatus.Pending ? TranscriptStatus.Complete : failure);
                        sealedStream = true;
                    }
                }
                if (!requestRunning && jobs.Count > 0 && failure == TranscriptStatus.Pending)
                    StartCoroutine(Recognize(jobs.Dequeue()));
            }
            catch (Exception error) { Fail(TranscriptStatus.MicrophoneFailed, error.Message); }
        }
        if (!windowStarted) CheckHealth();
    }

    private void BeginCapture()
    {
        windowStarted = true; captureStopped = sealedStream = readyCue = false;
        queued = submitted = lastPosition = 0; failure = TranscriptStatus.Pending;
        LatestConfirmed = LastError = ""; LastLatency = 0;
        wordHistory.Clear();
        ticket = match.CaptureTicket; session = match.TranscriptSession.ToString();
        role = match.IsRunoff || match.Runner.LocalPlayer == match.CurrentSpeaker ? TranscriptRole.Speaker : TranscriptRole.Counterpropagandist;
        captureStartMs = Mathf.Max(0, (int)Math.Ceiling((match.Runner.Tick.Raw - ticket.StartTick) * 1000.0 / match.Runner.TickRate));
        if (suppressMicrophone) { Fail(TranscriptStatus.MicrophoneFailed, "Microphone disabled by launch option."); return; }
        try
        {
            var devices = Microphone.devices;
            if (devices.Length == 0) throw new InvalidOperationException("No microphone found.");
            if (!Application.HasUserAuthorization(UserAuthorization.Microphone)) throw new InvalidOperationException("Microphone permission denied.");
            device = selectedDevice;
            if (!string.IsNullOrEmpty(device) && !devices.Contains(device)) throw new InvalidOperationException("Selected microphone is unavailable.");
            CaptureStatus = "Opening microphone — wait for MIC LIVE";
            openingAt = Time.realtimeSinceStartup;
            clip = Microphone.Start(device, false, 61, 16000);
            if (clip == null) throw new InvalidOperationException("Windows could not open the microphone.");
            rate = clip.frequency; channels = clip.channels;
            samples = new float[clip.samples * channels];
            // Read from sample zero; never discard a startup buffer or wait for STT to start capture.
        }
        catch (Exception error) { Fail(TranscriptStatus.MicrophoneFailed, error.Message); }
    }

    private void QueueSegment(int endMs)
    {
        int audioStart = Math.Max(captureStartMs, queued * 15000 - 1000);
        int audioEnd = Math.Min(endMs + 1000, captureStartMs + lastPosition * 1000 / rate);
        if (captureStopped) audioEnd = Math.Min(audioEnd, match.CaptureDurationMs);
        int from = Math.Max(0, (audioStart - captureStartMs) * rate / 1000);
        int to = Math.Min(lastPosition, Math.Max(0, (audioEnd - captureStartMs) * rate / 1000));
        if (clip != null && !clip.GetData(samples, 0)) throw new InvalidOperationException("Microphone audio read failed.");
        jobs.Enqueue(new Job { Index = queued++, EndMs = endMs, AudioStartMs = audioStart,
            Wav = to > from ? TranscriptAudio.Wav(samples, channels, rate, from, to) : null });
    }

    private IEnumerator Recognize(Job job)
    {
        requestRunning = true;
        string text = "";
        if (job.Wav != null)
        {
            activeWav = job.Wav;
            float began = Time.realtimeSinceStartup;
            using (var request = new UnityWebRequest(endpoint + "/transcribe", "POST"))
            {
                activeRequest = request; request.uploadHandler = new UploadHandlerRaw(job.Wav);
                request.downloadHandler = new DownloadHandlerBuffer(); request.timeout = 25;
                request.SetRequestHeader("Content-Type", "audio/wav");
                ServiceStatus = "Recognizing Turkish segment " + (job.Index + 1);
                yield return request.SendWebRequest();
                LastLatency = Time.realtimeSinceStartup - began;
                activeRequest = null;
                try
                {
                    if (request.result != UnityWebRequest.Result.Success)
                        throw new InvalidOperationException("STT " + request.responseCode + ": " + request.error);
                    if (request.downloadHandler.data.Length > 65536) throw new InvalidOperationException("STT response too large.");
                    text = TranscriptAudio.SelectWords(JsonUtility.FromJson<SttResponse>(request.downloadHandler.text),
                        job.AudioStartMs, job.Index * 15000, job.EndMs, wordHistory);
                    ServiceStatus = "Local STT ready";
                }
                catch (Exception error) { Fail(TranscriptStatus.RecognitionFailed, error.Message); }
            }
            Array.Clear(job.Wav, 0, job.Wav.Length);
            activeWav = null;
        }
        if (failure == TranscriptStatus.Pending && match != null && match.IsUsable &&
            match.CaptureTicket.StartTick == ticket.StartTick && job.Index == submitted)
        {
            try
            {
                match.SubmitLocalTranscript(ticket, session, role, job.Index, job.EndMs,
                    Math.Min(captureStartMs, job.EndMs), text);
                submitted++; LatestConfirmed = text;
            }
            catch (Exception error) { Fail(TranscriptStatus.RecognitionFailed, error.Message); }
        }
        requestRunning = false;
    }

    private void StopHardware()
    {
        if (captureStopped) return;
        captureStopped = true;
        if (clip != null)
        {
            try
            {
                int position = Microphone.GetPosition(device);
                if (position > lastPosition) lastPosition = position;
            }
            catch (Exception error) { LastError = error.Message; failure = TranscriptStatus.MicrophoneFailed; }
            finally
            {
                // Always release the device, even if it disappears while polling.
                try { Microphone.End(device); }
                catch (Exception error) { LastError = error.Message; failure = TranscriptStatus.MicrophoneFailed; }
            }
        }
        CaptureStatus = "Microphone closed; flushing final segments";
    }

    private void Fail(TranscriptStatus status, string error)
    {
        failure = status; LastError = error; StopHardware();
        CaptureStatus = "Microphone closed — " + status;
        foreach (var job in jobs) if (job.Wav != null) Array.Clear(job.Wav, 0, job.Wav.Length);
        jobs.Clear();
    }

    private void ReleaseClip()
    {
        if (samples != null) Array.Clear(samples, 0, samples.Length);
        samples = null;
        if (clip != null) Destroy(clip);
        clip = null;
    }

    public void StopCaptureAndDiscard()
    {
        StopHardware();
        activeRequest?.Abort(); activeRequest?.Dispose(); activeRequest = null;
        StopAllCoroutines(); requestRunning = false;
        // A stopped coroutine may never resume after SendWebRequest. Own its
        // managed upload buffer here as well as clearing it on normal completion.
        if (activeWav != null) Array.Clear(activeWav, 0, activeWav.Length);
        activeWav = null;
        foreach (var job in jobs) if (job.Wav != null) Array.Clear(job.Wav, 0, job.Wav.Length);
        jobs.Clear(); ReleaseClip(); windowStarted = false;
        wordHistory.Clear();
        CaptureStatus = "Not recording";
    }
    private void OnDisable() => StopCaptureAndDiscard();
    private void OnDestroy() => StopCaptureAndDiscard();
    private void OnApplicationQuit() => StopCaptureAndDiscard();

    private void CheckHealth()
    {
        if (Time.realtimeSinceStartup < nextHealth) return;
        nextHealth = Time.realtimeSinceStartup + 10;
        StartCoroutine(Health());
    }
    private IEnumerator Health()
    {
        using (var request = UnityWebRequest.Get(endpoint + "/health"))
        {
            request.timeout = 2;
            yield return request.SendWebRequest();
            ServiceStatus = request.result == UnityWebRequest.Result.Success ? "Local STT ready" : "STT unavailable: start Tools/SpeechToText/Start-Stt.ps1";
        }
    }

    public void DrawStatus(bool controls)
    {
        GUILayout.Label(CaptureStatus); // Recording cue is available in release builds too.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        GUILayout.Label("DEVELOPMENT DEBUG — microphone / Turkish STT");
        GUILayout.Label("Input: " + SelectedMicrophone);
        if (controls && !windowStarted)
        {
            if (GUILayout.Button("Microphone: next device"))
            {
                CycleMicrophone();
            }
        }
        GUILayout.Label(ServiceStatus + " | Segment " + Math.Min(queued + 1, 4) + " | " + LastLatency.ToString("F2") + "s");
        GUILayout.Label("Confirmed: " + (LatestConfirmed.Length == 0 ? "(empty)" : LatestConfirmed), new GUIStyle(GUI.skin.label) { wordWrap = true });
        if (LastError.Length > 0) GUILayout.Label("STT ERROR: " + LastError, new GUIStyle(GUI.skin.label) { wordWrap = true });
#endif
    }
}
