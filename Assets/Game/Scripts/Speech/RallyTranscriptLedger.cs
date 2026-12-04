using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public enum TranscriptRole { Speaker, Counterpropagandist }
public enum TranscriptStatus { Pending, Complete, MicrophoneFailed, RecognitionFailed, DeliveryTimedOut, Cancelled }

public sealed class RallyTranscriptSegment
{
    public readonly string Session, Text;
    public readonly int City, Speech, SpeechStartTick, Player, Index, StartMs, EndMs, CaptureStartMs;
    public readonly TranscriptRole Role;
    public bool IsFinal => true; // Provisional recognition never enters the ledger.
    public RallyTranscriptSegment(string session, int city, int speech, int tick, int player,
        TranscriptRole role, int index, int end, int captureStart, string text)
    {
        Session = session; City = city; Speech = speech; SpeechStartTick = tick; Player = player;
        Role = role; Index = index; StartMs = index * RallyTranscriptLedger.IntervalMs;
        EndMs = end; CaptureStartMs = captureStart; Text = text;
    }
}

// Host-owned, bounded, per-turn inbox. No globally replicated transcript text.
public sealed class RallyTranscriptLedger
{
    public const int MaxDurationMs = (int)MatchController.SpeechSeconds * 1000, MaxSegments = (MaxDurationMs + 14999) / 15000;
    public const int IntervalMs = 15000, MaxTextBytes = 2048, PartBytes = 180, MaxParts = 16;
    public readonly string Session;
    public readonly int City, Speech, StartTick;
    public int EndMs { get; private set; } = -1;
    public bool Closed => EndMs >= 0;
    private sealed class Stream
    {
        public int Player, Parts, End, CaptureStart, NextPart;
        public TranscriptRole Role;
        public TranscriptStatus Status;
        public readonly List<RallyTranscriptSegment> Segments = new List<RallyTranscriptSegment>();
        public readonly StringBuilder Pending = new StringBuilder();
    }
    private readonly Stream[] streams;
    public bool Ready => Closed && streams.All(s => s.Status != TranscriptStatus.Pending);
    public RallyTranscriptLedger(string session, int city, int speech, int tick, int speaker, int other)
    {
        Session = session; City = city; Speech = speech; StartTick = tick;
        streams = new[] { new Stream { Player = speaker, Role = TranscriptRole.Speaker },
                         new Stream { Player = other, Role = TranscriptRole.Counterpropagandist } };
    }
    public bool Matches(string session, int city, int speech, int tick) =>
        Session == session && City == city && Speech == speech && StartTick == tick;
    public IReadOnlyList<RallyTranscriptSegment> SegmentsFor(int player) =>
        Array.AsReadOnly(streams.First(s => s.Player == player).Segments.ToArray());
    public TranscriptStatus StatusFor(int player) => streams.First(s => s.Player == player).Status;
    public string TextFor(int player) => string.Join(" ", SegmentsFor(player).Select(s => s.Text).Where(s => s.Length > 0));
    public void Close(int milliseconds) { if (!Closed) EndMs = Math.Max(0, Math.Min(MaxDurationMs, milliseconds)); }
    public void Expire(TranscriptStatus reason)
    {
        foreach (var stream in streams.Where(s => s.Status == TranscriptStatus.Pending))
        { stream.Status = reason; stream.Pending.Clear(); }
    }

    public bool AcceptPart(int player, TranscriptRole role, int index, int endMs, int captureStartMs,
        int part, int parts, string text, int elapsedMs)
    {
        var stream = streams.FirstOrDefault(s => s.Player == player);
        int expectedEnd = Math.Min((index + 1) * IntervalMs, Closed ? EndMs : MaxDurationMs);
        if (stream == null || stream.Role != role || stream.Status != TranscriptStatus.Pending ||
            index != stream.Segments.Count || index < 0 || index >= MaxSegments || expectedEnd <= index * IntervalMs ||
            endMs != expectedEnd || endMs > elapsedMs || captureStartMs < 0 || captureStartMs > endMs ||
            parts < 1 || parts > MaxParts || part != stream.NextPart || part >= parts ||
            text == null || Encoding.UTF8.GetByteCount(text) > PartBytes ||
            text.Any(c => char.IsControl(c)) || text.Any(char.IsSurrogate)) return false;
        if (part == 0)
        {
            if (stream.Segments.Count > 0 && stream.Segments[0].CaptureStartMs != captureStartMs) return false;
            stream.Parts = parts; stream.End = endMs; stream.CaptureStart = captureStartMs;
        }
        if (stream.Parts != parts || stream.End != endMs || stream.CaptureStart != captureStartMs ||
            Encoding.UTF8.GetByteCount(stream.Pending.ToString()) + Encoding.UTF8.GetByteCount(text) > MaxTextBytes) return false;
        stream.Pending.Append(text); stream.NextPart++;
        if (stream.NextPart == parts)
        {
            stream.Segments.Add(new RallyTranscriptSegment(Session, City, Speech, StartTick, player,
                role, index, endMs, captureStartMs, stream.Pending.ToString().Trim()));
            stream.Pending.Clear(); stream.NextPart = 0;
        }
        return true;
    }

    public bool Seal(int player, int segmentCount, TranscriptStatus status)
    {
        var stream = streams.FirstOrDefault(s => s.Player == player);
        if (!Closed || stream == null || stream.Status != TranscriptStatus.Pending ||
            segmentCount != stream.Segments.Count ||
            (status != TranscriptStatus.Complete && status != TranscriptStatus.MicrophoneFailed &&
             status != TranscriptStatus.RecognitionFailed)) return false;
        if (status == TranscriptStatus.Complete &&
            (stream.NextPart != 0 || segmentCount != (EndMs + IntervalMs - 1) / IntervalMs)) return false;
        stream.Status = status; stream.Pending.Clear();
        return true;
    }

    public static IEnumerable<string> Split(string text)
    {
        if (text == null || Encoding.UTF8.GetByteCount(text) > MaxTextBytes || text.Any(char.IsSurrogate) || text.Any(char.IsControl))
            throw new ArgumentException("Transcript exceeds bounds or contains invalid characters.");
        var part = new StringBuilder(); int bytes = 0;
        foreach (char c in text)
        {
            int length = Encoding.UTF8.GetByteCount(new[] { c });
            if (bytes + length > PartBytes) { yield return part.ToString(); part.Clear(); bytes = 0; }
            part.Append(c); bytes += length;
        }
        if (part.Length > 0 || text.Length == 0) yield return part.ToString();
    }
}
