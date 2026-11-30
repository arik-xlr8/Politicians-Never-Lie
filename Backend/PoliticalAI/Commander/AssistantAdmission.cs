namespace PoliticalAI.Commander;

// Optional advice never queues ahead of a critical scoring request. Critical work
// cancels the optional HTTP inference immediately and never waits for this gate.
public sealed class AssistantAdmission
{
    readonly object gate = new();
    int critical;
    CancellationTokenSource? optional;
    public IDisposable Critical()
    {
        lock (gate) { critical++; optional?.Cancel(); }
        return new Cleanup(() => { lock (gate) critical--; });
    }
    public IDisposable Begin(CancellationTokenSource cancellation)
    {
        lock (gate)
        {
            if (critical != 0 || optional != null) throw new CommanderException("assistant_busy", "Konuşma değerlendirmesi öncelikli. Lütfen daha sonra deneyin.", 429);
            optional = cancellation;
        }
        return new Cleanup(() => { lock (gate) { if (optional == cancellation) optional = null; } });
    }
    sealed class Cleanup(Action action) : IDisposable
    {
        Action? pending = action;
        public void Dispose() => Interlocked.Exchange(ref pending, null)?.Invoke();
    }
}
