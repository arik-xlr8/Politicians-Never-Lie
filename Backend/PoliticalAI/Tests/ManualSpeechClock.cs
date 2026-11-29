namespace PoliticalAI.Tests;

// Deterministic critical-deadline tests; no package or wall-clock delay required.
internal sealed class ManualSpeechClock : TimeProvider
{
    private long ticks;
    private readonly List<Timer> timers = new();
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;
    public override long GetTimestamp() => ticks;
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new Timer(this, callback, state); timers.Add(timer); timer.Change(dueTime, period); return timer;
    }
    public void Advance(double seconds)
    {
        ticks += TimeSpan.FromSeconds(seconds).Ticks;
        foreach (var timer in timers.ToArray()) timer.Fire(ticks);
    }
    private sealed class Timer(ManualSpeechClock clock, TimerCallback callback, object? state) : ITimer
    {
        private long due = long.MaxValue;
        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            if (period != Timeout.InfiniteTimeSpan) throw new NotSupportedException("One-shot deadline timer only.");
            due = dueTime == Timeout.InfiniteTimeSpan ? long.MaxValue : clock.ticks + dueTime.Ticks; return true;
        }
        public void Fire(long now) { if (now < due) return; due = long.MaxValue; callback(state); }
        public void Dispose() => due = long.MaxValue;
        public ValueTask DisposeAsync() { Dispose(); return ValueTask.CompletedTask; }
    }
}
