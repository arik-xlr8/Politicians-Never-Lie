using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallySpeechChecks
{
    [MenuItem("Tools/Political Mayhem/Task 4/Run checks")]
    public static void RunChecks()
    {
        RallyTurnChecks.RunChecks();
        var ledger = new RallyTranscriptLedger("session", 0, 0, 100, 1, 2);
        Require(!ledger.Matches("old", 0, 0, 100) && !ledger.Matches("session", 0, 1, 100), "Stale ticket accepted.");
        Require(!ledger.AcceptPart(3, TranscriptRole.Speaker, 0, 15000, 0, 0, 1, "bad", 15000), "Wrong owner accepted.");
        Require(!ledger.AcceptPart(2, TranscriptRole.Speaker, 0, 15000, 0, 0, 1, "bad", 15000), "Wrong role accepted.");
        Require(!ledger.AcceptPart(1, TranscriptRole.Speaker, 1, 30000, 0, 0, 1, "bad", 30000), "Out-of-order segment accepted.");
        Require(!ledger.AcceptPart(1, TranscriptRole.Speaker, 0, 15000, 0, 0, 1, "bad", 14999), "Future audio accepted.");
        Require(!ledger.AcceptPart(1, TranscriptRole.Speaker, 0, 15000, 0, 0, 1, new string('x', 181), 15000), "Oversized part accepted.");
        string text = string.Concat(Enumerable.Repeat("Türkçe eğitim ulaşım. ", 40));
        var parts = RallyTranscriptLedger.Split(text).ToArray();
        Require(parts.Length > 1 && parts.All(p => Encoding.UTF8.GetByteCount(p) <= 180), "Fragment bounds failed.");
        for (int i = 0; i < parts.Length; i++)
        {
            Require(ledger.AcceptPart(1, TranscriptRole.Speaker, 0, 15000, 0, i, parts.Length, parts[i], 16000), "Valid part rejected.");
            Require(!ledger.AcceptPart(1, TranscriptRole.Speaker, 0, 15000, 0, i, parts.Length, parts[i], 16000), "Duplicate part accepted.");
        }
        Require(ledger.TextFor(1) == text.Trim() && ledger.TextFor(2) == "", "Players mixed or text duplicated.");
        Require(!ledger.Seal(1, 1, TranscriptStatus.Complete), "Seal accepted during capture.");
        ledger.Close(17000);
        Require(!ledger.AcceptPart(1, TranscriptRole.Speaker, 1, 30000, 0, 0, 1, "late", 30000), "Post-end segment accepted.");
        Require(ledger.AcceptPart(1, TranscriptRole.Speaker, 1, 17000, 0, 0, 1, "Son söz.", 17000), "Closed-window final flush rejected.");
        Require(ledger.Seal(1, 2, TranscriptStatus.Complete), "Final seal rejected.");
        Require(!ledger.Seal(1, 2, TranscriptStatus.Complete), "Duplicate seal accepted.");
        Require(ledger.Seal(2, 0, TranscriptStatus.MicrophoneFailed) && ledger.Ready, "Missing microphone failed to terminate its stream.");
        Require(ledger.TextFor(2) == "" && ledger.StatusFor(2) == TranscriptStatus.MicrophoneFailed, "Failure fabricated speech.");
        Require(ledger.SegmentsFor(1)[1].StartMs == 15000 && ledger.SegmentsFor(1)[1].EndMs == 17000 &&
            ledger.SegmentsFor(1)[1].Player == 1 && ledger.SegmentsFor(1)[1].IsFinal, "Attribution incorrect.");
        var timeout = new RallyTranscriptLedger("session", 0, 1, 200, 2, 1);
        timeout.Close(60000); timeout.Expire(TranscriptStatus.DeliveryTimedOut);
        Require(timeout.Ready && !timeout.AcceptPart(2, TranscriptRole.Speaker, 0, 15000, 0, 0, 1, "late", 60000), "Expired receipt window accepted text.");
        var response = new SttResponse { confirmed = true, language = "tr", words = new[] {
            new SttWord { start = 0, end = .3f, text = "Merhaba" },
            new SttWord { start = 14.8f, end = 15.2f, text = " dünya" },
            new SttWord { start = 15.4f, end = 16, text = " bugün" } } };
        Require(TranscriptAudio.SelectWords(response, 0, 0, 15000) == "Merhaba", "First word clipped.");
        Require(TranscriptAudio.SelectWords(response, 0, 15000, 17000) == "dünya bugün", "Boundary word duplicated or lost.");
        var history = new System.Collections.Generic.List<TranscriptAudio.ConfirmedWord>();
        var overlap = new SttResponse { confirmed = true, language = "tr", words = new[] {
            new SttWord { start = 14.7f, end = 15.1f, text = "dünya" } } };
        Require(TranscriptAudio.SelectWords(overlap, 0, 0, 15000, history) == "dünya", "Crossing word dropped.");
        overlap.words = new[] { new SttWord { start = .8f, end = 1.3f, text = " dünya" },
            new SttWord { start = 1.4f, end = 1.8f, text = " dünya" } };
        Require(TranscriptAudio.SelectWords(overlap, 14000, 15000, 17000, history) == "dünya",
            "Timestamp drift duplicated a boundary word or removed an intentional repetition.");
        response.confirmed = false;
        bool rejected = false;
        try { TranscriptAudio.SelectWords(response, 0, 0, 15000); } catch { rejected = true; }
        Require(rejected, "Partial hypothesis accepted.");
        byte[] wav = TranscriptAudio.Wav(new[] { .5f, -.5f, .25f, .25f }, 2, 16000, 0, 2);
        Require(wav.Length == 48 && BitConverter.ToInt16(wav, 44) == 0 && BitConverter.ToInt16(wav, 46) > 0, "PCM downmix/header incorrect.");
        Debug.Log("TASK4 CHECKS PASSED: Task 1-3 regression checks; transcript identity, order, duplicates, bounds, early flush, failures, delivery expiry, first/boundary words, provisional rejection, PCM WAV.");
    }

    [MenuItem("Tools/Political Mayhem/Task 4/Build Windows development player")]
    public static void BuildWindows() => Build(BuildOptions.Development, "Builds/Task4/PoliticiansNeverLie.exe");
    [MenuItem("Tools/Political Mayhem/Task 4/Build Windows release player")]
    public static void BuildRelease() => Build(BuildOptions.None, "Builds/Task4Release/PoliticiansNeverLie.exe");
    private static void Build(BuildOptions options, string path)
    {
        RunChecks();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MatchInitializationChecks.ScenePath },
            target = BuildTarget.StandaloneWindows64, locationPathName = path, options = options });
        Require(report.summary.result == BuildResult.Succeeded, "Task 4 build failed.");
        Debug.Log("TASK4 BUILD PASSED: " + report.summary.outputPath);
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
