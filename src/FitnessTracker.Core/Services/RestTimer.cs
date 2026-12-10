namespace FitnessTracker.Core.Services;

/// <summary>
/// Rest timer between sets. Stores only the end time (plus the total for progress), so it
/// stays correct across reloads and while the app is in the background. No internal timer:
/// the UI polls <see cref="Remaining"/>.
/// </summary>
public sealed class RestTimer(TimeProvider time)
{
    public DateTimeOffset? EndsAt { get; private set; }

    /// <summary>Total length in seconds, including adjustments.</summary>
    public int TotalSeconds { get; private set; }

    /// <summary>Time left when the timer was paused; null while not paused.</summary>
    public TimeSpan? PausedRemaining { get; private set; }

    public bool IsPaused => PausedRemaining is not null;

    public event Action? Changed;

    private DateTimeOffset Now => time.GetUtcNow();

    public TimeSpan Remaining
    {
        get
        {
            if (EndsAt is not { } end) return TimeSpan.Zero;
            if (PausedRemaining is { } paused) return paused;
            var left = end - Now;
            if (left < TimeSpan.Zero) return TimeSpan.Zero;
            var total = TimeSpan.FromSeconds(TotalSeconds);
            return left > total ? total : left;
        }
    }

    public bool IsRunning => EndsAt is not null && Remaining > TimeSpan.Zero;

    public bool IsFinished => EndsAt is not null && Remaining == TimeSpan.Zero;

    /// <summary>Elapsed part of the rest, 0 to 1.</summary>
    public double Fraction => TotalSeconds <= 0 || EndsAt is null
        ? 0
        : Math.Clamp(1 - Remaining.TotalSeconds / TotalSeconds, 0, 1);

    public void Start(int seconds)
    {
        if (seconds <= 0) return;
        TotalSeconds = seconds;
        PausedRemaining = null;
        EndsAt = Now.AddSeconds(seconds);
        Changed?.Invoke();
    }

    /// <summary>Adds or removes time; the end never moves before now.</summary>
    public void Adjust(int deltaSeconds)
    {
        if (EndsAt is not { } end) return;
        if (PausedRemaining is { } paused)
        {
            PausedRemaining = TimeSpan.FromSeconds(Math.Max(1, paused.TotalSeconds + deltaSeconds));
            TotalSeconds = Math.Max(1, TotalSeconds + deltaSeconds);
            Changed?.Invoke();
            return;
        }
        var newEnd = end.AddSeconds(deltaSeconds);
        if (newEnd < Now) newEnd = Now;
        EndsAt = newEnd;
        TotalSeconds = Math.Max(1, TotalSeconds + deltaSeconds);
        Changed?.Invoke();
    }

    /// <summary>Freezes a running rest (e.g. while the workout is paused).</summary>
    public void Pause()
    {
        if (EndsAt is null || IsPaused || Remaining <= TimeSpan.Zero) return;
        PausedRemaining = Remaining;
        Changed?.Invoke();
    }

    public void Resume()
    {
        if (PausedRemaining is not { } left) return;
        PausedRemaining = null;
        EndsAt = Now.Add(left);
        Changed?.Invoke();
    }

    public void Skip()
    {
        PausedRemaining = null;
        EndsAt = null;
        TotalSeconds = 0;
        Changed?.Invoke();
    }

    /// <summary>Restores a timer saved before a reload.</summary>
    public void Restore(DateTimeOffset? endsAt, int totalSeconds, TimeSpan? pausedRemaining = null)
    {
        PausedRemaining = endsAt is null ? null : pausedRemaining;
        EndsAt = endsAt;
        TotalSeconds = endsAt is null ? 0 : Math.Max(1, totalSeconds);
        Changed?.Invoke();
    }
}
