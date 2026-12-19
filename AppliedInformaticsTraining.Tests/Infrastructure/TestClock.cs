namespace AppliedInformaticsTraining.Tests.Infrastructure;

/// <summary>
/// The app's clock during tests (replaces <see cref="TimeProvider.System"/>). It follows the real clock plus an offset,
/// so a test can jump to "minute 16 of the exam" or "00:00 of the day after the class ends" without touching the
/// machine's time. Tests run one at a time (xunit.runner.json), and every test that moves the clock resets it in a
/// finally block (use <see cref="Use"/>).
/// </summary>
public sealed class TestClock : TimeProvider
{
    private TimeSpan _offset;

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + _offset;

    /// <summary>Moves the clock forward (or back with a negative value).</summary>
    public void Advance(TimeSpan by) => _offset += by;

    /// <summary>Sets the local time (the app's "giờ Việt Nam": the machine's time zone) to <paramref name="local"/>.</summary>
    public void SetLocalNow(DateTime local)
    {
        var target = new DateTimeOffset(local, LocalTimeZone.GetUtcOffset(local));
        _offset = target - base.GetUtcNow();
    }

    public void Reset() => _offset = TimeSpan.Zero;

    /// <summary>Usage: <c>using var _ = Clock.Use();</c> then move the clock; it is reset when the test ends.</summary>
    public IDisposable Use() => new ResetOnDispose(this);

    private sealed class ResetOnDispose(TestClock clock) : IDisposable
    {
        public void Dispose() => clock.Reset();
    }
}
