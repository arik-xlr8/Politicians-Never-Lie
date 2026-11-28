using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Globalization;
using UnityEngine;

[Serializable] public sealed class SttWord { public float start, end; public string text; }
[Serializable] public sealed class SttResponse
{
    public SttWord[] words;
    public string language, error;
    public bool confirmed;
    public float latencySeconds;
}

public static class TranscriptAudio
{
    public sealed class ConfirmedWord { public float StartMs, EndMs; public string Text; }
    // Include context on both sides of each interval, then assign each recognized
    // word once by its midpoint. Never append a provisional full-text hypothesis.
    public static string SelectWords(SttResponse response, int audioStartMs, int startMs, int endMs,
        List<ConfirmedWord> history = null)
    {
        if (response == null || !response.confirmed || response.language != "tr" || response.words == null || response.words.Length > 512)
            throw new InvalidDataException("Unconfirmed or invalid STT response.");
        var text = new StringBuilder(); float previousStart = -1;
        var accepted = new List<ConfirmedWord>();
        var matched = new HashSet<ConfirmedWord>();
        foreach (var word in response.words)
        {
            if (word == null || word.text == null || float.IsNaN(word.start) || float.IsNaN(word.end) ||
                float.IsInfinity(word.start) || float.IsInfinity(word.end) || word.start < previousStart ||
                word.start < 0 || word.end < word.start || word.end > 18.1f)
                throw new InvalidDataException("Invalid STT word timestamps.");
            previousStart = word.start;
            float absoluteStart = audioStartMs + word.start * 1000;
            float absoluteEnd = audioStartMs + word.end * 1000;
            float middle = audioStartMs + (word.start + word.end) * 500;
            // Keep a crossing word even if the next decode shifts its midpoint
            // backward. Suppress only the same word at overlapping audio time,
            // never an intentional repetition at a later time.
            if ((middle >= startMs || (history != null && absoluteEnd > startMs)) && middle < endMs)
            {
                string token = word.text.Trim();
                if (token.Length == 0) continue;
                string key = token.Trim('.', ',', '!', '?', ':', ';').ToLower(CultureInfo.GetCultureInfo("tr-TR"));
                var duplicate = history?.FirstOrDefault(w => !matched.Contains(w) && w.Text == key &&
                    w.StartMs < absoluteEnd && w.EndMs > absoluteStart);
                if (duplicate != null) { matched.Add(duplicate); continue; }
                // Word timestamps are estimates: overlapping repeated words within
                // this decode are speech, not another interval's duplicate.
                // Whisper normally includes leading spaces, but the word contract
                // also permits separate unspaced words and punctuation tokens.
                if (text.Length > 0 && ".,!?;:…)]}".IndexOf(token[0]) < 0 &&
                    "([{".IndexOf(text[text.Length - 1]) < 0) text.Append(' ');
                text.Append(token);
                accepted.Add(new ConfirmedWord { StartMs = absoluteStart, EndMs = absoluteEnd, Text = key });
            }
        }
        string clean = string.Join(" ", text.ToString().Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
        if (Encoding.UTF8.GetByteCount(clean) > RallyTranscriptLedger.MaxTextBytes)
            throw new InvalidDataException("STT transcript exceeds the segment limit.");
        // Commit only after the entire response passes validation.
        history?.AddRange(accepted);
        history?.RemoveAll(w => w.EndMs < endMs - 2000);
        return clean;
    }

    public static byte[] Wav(float[] interleaved, int channels, int rate, int fromFrame, int toFrame)
    {
        if (channels < 1 || rate < 8000 || rate > 48000 || fromFrame < 0 || toFrame <= fromFrame ||
            toFrame * channels > interleaved.Length || toFrame - fromFrame > rate * 18)
            throw new ArgumentException("Audio range is invalid.");
        using (var stream = new MemoryStream())
        using (var writer = new BinaryWriter(stream))
        {
            int size = (toFrame - fromFrame) * 2;
            writer.Write(Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + size);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16);
            writer.Write((short)1); writer.Write((short)1); writer.Write(rate); writer.Write(rate * 2);
            writer.Write((short)2); writer.Write((short)16); writer.Write(Encoding.ASCII.GetBytes("data")); writer.Write(size);
            for (int frame = fromFrame; frame < toFrame; frame++)
            {
                float value = 0;
                for (int c = 0; c < channels; c++) value += interleaved[frame * channels + c];
                value /= channels;
                if (float.IsNaN(value) || float.IsInfinity(value)) value = 0;
                writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(value, -1, 1) * 32767));
            }
            return stream.ToArray();
        }
    }
}
