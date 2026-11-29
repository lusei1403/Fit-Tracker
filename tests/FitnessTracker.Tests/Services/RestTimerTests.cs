using FitnessTracker.Core.Services;
using FitnessTracker.Tests.Fakes;

namespace FitnessTracker.Tests.Services;

public class RestTimerTests
{
    private readonly FakeTime _time = new(new DateTime(2026, 11, 26, 18, 0, 0));

    [Fact]
    public void Counts_down_from_start()
    {
        var t = new RestTimer(_time);
        t.Start(120);
        _time.Now = _time.Now.AddSeconds(30);
        Assert.Equal(TimeSpan.FromSeconds(90), t.Remaining);
        Assert.True(t.IsRunning);
        Assert.False(t.IsFinished);
        Assert.Equal(0.25, t.Fraction, 3);
    }

    [Fact]
    public void Adjust_adds_and_never_goes_below_now()
    {
        var t = new RestTimer(_time);
        t.Start(60);
        t.Adjust(15);
        Assert.Equal(TimeSpan.FromSeconds(75), t.Remaining);
        t.Adjust(-200);
        Assert.Equal(TimeSpan.Zero, t.Remaining);
        Assert.True(t.IsFinished);
        Assert.False(t.IsRunning);
    }

    [Fact]
    public void Adjust_without_running_timer_does_nothing()
    {
        var t = new RestTimer(_time);
        t.Adjust(15);
        Assert.Null(t.EndsAt);
    }

    [Fact]
    public void Finishes_when_time_is_up()
    {
        var t = new RestTimer(_time);
        t.Start(60);
        _time.Now = _time.Now.AddSeconds(61);
        Assert.True(t.IsFinished);
        Assert.Equal(TimeSpan.Zero, t.Remaining);
        Assert.Equal(1.0, t.Fraction);
    }

    [Fact]
    public void Skip_stops()
    {
        var t = new RestTimer(_time);
        t.Start(60);
        t.Skip();
        Assert.False(t.IsRunning);
        Assert.False(t.IsFinished);
        Assert.Null(t.EndsAt);
    }

    [Fact]
    public void Restore_past_end_is_finished_and_future_end_is_running()
    {
        var t = new RestTimer(_time);
        t.Restore(_time.GetUtcNow().AddSeconds(-5), 90);
        Assert.True(t.IsFinished);
        t.Restore(_time.GetUtcNow().AddSeconds(40), 90);
        Assert.True(t.IsRunning);
        Assert.Equal(TimeSpan.FromSeconds(40), t.Remaining);
        t.Restore(null, 0);
        Assert.False(t.IsRunning);
    }

    [Fact]
    public void Clock_moving_backwards_stays_in_range()
    {
        var t = new RestTimer(_time);
        t.Start(60);
        _time.Now = _time.Now.AddMinutes(-10);
        Assert.Equal(TimeSpan.FromSeconds(60), t.Remaining);
        Assert.InRange(t.Fraction, 0.0, 1.0);
    }

    [Fact]
    public void Changed_fires_on_state_changes()
    {
        var t = new RestTimer(_time);
        var count = 0;
        t.Changed += () => count++;
        t.Start(60); t.Adjust(10); t.Skip();
        Assert.Equal(3, count);
    }

    [Fact]
    public void Start_rejects_non_positive_duration()
    {
        var t = new RestTimer(_time);
        t.Start(0);
        Assert.Null(t.EndsAt);
    }
}
