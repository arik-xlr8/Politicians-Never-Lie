using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallySttReliabilityChecks
{
    private static SttWord Word(float start, float end, string text) => new SttWord { start = start, end = end, text = text };
    private static SttResponse Words(params SttWord[] words) => new SttResponse { language = "tr", confirmed = true, words = words };
    private static void Equal(string expected, string actual) { if (expected != actual) throw new Exception("Expected [" + expected + "], got [" + actual + "]"); }

    [MenuItem("Tools/Political Mayhem/Task 7.5 Phase C/Run focused checks")]
    public static void RunFocused()
    {
        int failures = 0, passed = 0;
        void Check(string name, Action test)
        {
            try { test(); passed++; Debug.Log("PHASE C PASS: " + name); }
            catch (Exception e) { failures++; Debug.Log("PHASE C FAIL: " + name + ": " + e.Message); }
        }
        Check("Unspaced words and punctuation", () => Equal("Merhaba dünya!", TranscriptAudio.SelectWords(
            Words(Word(0, .2f, "Merhaba"), Word(.3f, .6f, "dünya"), Word(.6f, .6f, " !")), 0, 0, 1000)));
        Check("Intentional repetition with overlapping timestamp estimates", () => Equal("evet evet", TranscriptAudio.SelectWords(
            Words(Word(.1f, .5f, "evet"), Word(.4f, .8f, " evet")), 0, 0, 1000, new List<TranscriptAudio.ConfirmedWord>())));
        Check("Turkish casing across overlap", () =>
        {
            var history = new List<TranscriptAudio.ConfirmedWord>();
            Equal("İstanbul", TranscriptAudio.SelectWords(Words(Word(14.6f, 15.1f, "İstanbul")), 0, 0, 15000, history));
            Equal("", TranscriptAudio.SelectWords(Words(Word(.7f, 1.4f, " istanbul")), 14000, 15000, 30000, history));
        });
        Check("One prior word cannot remove two repeated words", () =>
        {
            var history = new List<TranscriptAudio.ConfirmedWord>();
            Equal("evet", TranscriptAudio.SelectWords(Words(Word(14.6f, 15.1f, "evet")), 0, 0, 15000, history));
            Equal("evet", TranscriptAudio.SelectWords(Words(Word(.7f, 1.2f, "evet"), Word(1, 1.4f, "evet")), 14000, 15000, 17000, history));
        });
        Check("Oversized rejection leaves history unchanged", () =>
        {
            var history = new List<TranscriptAudio.ConfirmedWord>();
            bool rejected = false;
            try { TranscriptAudio.SelectWords(Words(Word(0, 1, new string('x', 2049))), 0, 0, 2000, history); }
            catch (System.IO.InvalidDataException) { rejected = true; }
            if (!rejected || history.Count != 0) throw new Exception("Oversized response committed history.");
        });
        Check("Malformed response does not partially commit history", () =>
        {
            var history = new List<TranscriptAudio.ConfirmedWord>();
            try { TranscriptAudio.SelectWords(Words(Word(0, .2f, "Merhaba"), Word(float.NaN, 1, "bozuk")), 0, 0, 1000, history); }
            catch (System.IO.InvalidDataException) { }
            if (history.Count != 0) throw new Exception("Rejected response changed confirmed history.");
        });
        Check("Four intervals, exact boundaries and short final ending", () =>
        {
            var history = new List<TranscriptAudio.ConfirmedWord>();
            Equal("Merhaba", TranscriptAudio.SelectWords(Words(Word(0, .2f, "Merhaba"), Word(14.8f, 15.2f, " eğitim")), 0, 0, 15000, history));
            Equal("eğitim", TranscriptAudio.SelectWords(Words(Word(.8f, 1.2f, " eğitim"), Word(15.8f, 16.2f, " sağlık")), 14000, 15000, 30000, history));
            Equal("sağlık", TranscriptAudio.SelectWords(Words(Word(.8f, 1.2f, " sağlık"), Word(15.8f, 16.2f, " ulaşım")), 29000, 30000, 45000, history));
            Equal("ulaşım", TranscriptAudio.SelectWords(Words(Word(.8f, 1.2f, " ulaşım")), 44000, 45000, 45500, history));
            Equal("Merhaba", TranscriptAudio.SelectWords(Words(Word(0, .15f, "Merhaba")), 150, 0, 350));
            Equal("", TranscriptAudio.SelectWords(Words(), 0, 0, 350));
        });
        Check("Discard clears queued and in-flight memory without opening microphone", () =>
        {
            var go = new GameObject("STT CLEANUP CHECK ONLY"); go.SetActive(false);
            var mic = go.AddComponent<RallyMicrophone>();
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var pending = typeof(RallyMicrophone).GetNestedType("Job", BindingFlags.NonPublic);
            object job = Activator.CreateInstance(pending);
            var queuedAudio = new byte[] { 1, 2, 3 };
            pending.GetField("Wav").SetValue(job, queuedAudio);
            object queue = typeof(RallyMicrophone).GetField("jobs", flags).GetValue(mic);
            queue.GetType().GetMethod("Enqueue").Invoke(queue, new[] { job });
            var samples = new float[] { .1f, .2f };
            typeof(RallyMicrophone).GetField("samples", flags).SetValue(mic, samples);
            var active = typeof(RallyMicrophone).GetField("activeWav", flags);
            var inFlight = new byte[] { 4, 5, 6 };
            try
            {
                if (active == null) throw new Exception("In-flight WAV has no explicit cancellation cleanup owner.");
                active.SetValue(mic, inFlight);
                mic.StopCaptureAndDiscard(); mic.StopCaptureAndDiscard();
                if (Array.Exists(queuedAudio, b => b != 0) || Array.Exists(inFlight, b => b != 0) || Array.Exists(samples, f => f != 0))
                    throw new Exception("Audio remains after repeated discard.");
                if (mic.IsCapturing || mic.CaptureStatus != "Not recording") throw new Exception("Recorder not reset.");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        });
        Debug.Log($"PHASE C FOCUSED RESULTS: {passed} passed; {failures} failed.");
        if (failures > 0) throw new Exception("Phase C STT focused regression failure.");
    }

    public static void RunChecks() { RallyCityReadyChecks.RunChecks(); RunFocused(); }
    public static void BuildWindows() => Build(BuildOptions.Development, "Builds/Task7_5PhaseC/PoliticiansNeverLie.exe");
    public static void BuildRelease() => Build(BuildOptions.None, "Builds/Task7_5PhaseCRelease/PoliticiansNeverLie.exe");
    private static void Build(BuildOptions options, string path)
    {
        RunChecks();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MatchInitializationChecks.ScenePath },
            target = BuildTarget.StandaloneWindows64, locationPathName = path, options = options });
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Phase C build failed.");
        Debug.Log("PHASE C BUILD PASSED: " + System.IO.Path.GetFullPath(path));
    }
}
