using FitnessTracker.Core.Models;
using FitnessTracker.Core.Services;
using FitnessTracker.Core.Validation;
using FitnessTracker.Tests.Fakes;

namespace FitnessTracker.Tests.Services;

public class PauseTests
{
    private static readonly Guid Bench = SeedData.Exercises.Single(e => e.Name == "Bankdrücken").Id;

    [Fact]
    public async Task Pauses_are_not_counted_as_training_time()
    {
        var app = await new TestApp().SeededAsync();
        var svc = app.WorkoutService;
        var w = await svc.StartAsync();
        var we = await svc.AddExerciseAsync(w, Bench);

        app.Time.Now = app.Time.Now.AddMinutes(10);
        await svc.PauseAsync(w);
        Assert.True(w.IsPaused);
        await svc.PauseAsync(w); // a second pause does not restart it
        app.Time.Now = app.Time.Now.AddMinutes(15);
        Assert.Equal(TimeSpan.FromMinutes(10), w.ActiveDuration(app.Time.Now)); // clock frozen
        await svc.ResumeAsync(w);
        Assert.False(w.IsPaused);
        Assert.Equal(15 * 60, w.PausedSeconds);

        app.Time.Now = app.Time.Now.AddMinutes(20);
        await svc.SetCompletedAsync(w, we.Sets[0], true);
        await svc.FinishAsync(w);
        Assert.Equal(TimeSpan.FromMinutes(30), w.Duration);
        Assert.Equal(TimeSpan.FromMinutes(30), (await svc.GetAsync(w.Id))!.Duration); // persisted
    }

    [Fact]
    public async Task Checking_off_a_set_or_finishing_ends_the_pause()
    {
        var app = await new TestApp().SeededAsync();
        var svc = app.WorkoutService;
        var w = await svc.StartAsync();
        var we = await svc.AddExerciseAsync(w, Bench);
        await svc.PauseAsync(w);
        app.Time.Now = app.Time.Now.AddMinutes(5);
        await svc.SetCompletedAsync(w, we.Sets[0], true);
        Assert.False(w.IsPaused);
        Assert.Equal(300, w.PausedSeconds);

        await svc.PauseAsync(w);
        app.Time.Now = app.Time.Now.AddMinutes(5);
        await svc.FinishAsync(w);
        Assert.Null(w.PausedAt);
        Assert.Equal(600, w.PausedSeconds);
        Assert.Equal(TimeSpan.Zero, w.Duration);
    }

    [Fact]
    public void Old_workouts_without_pauses_keep_their_duration_and_bad_values_are_rejected()
    {
        var start = new DateTime(2026, 11, 1, 18, 0, 0);
        var w = new Workout { StartedAt = start, CompletedAt = start.AddMinutes(45) };
        Assert.Equal(TimeSpan.FromMinutes(45), w.Duration);
        Assert.Empty(WorkoutValidator.Validate(w));

        w.PausedSeconds = 46 * 60;
        Assert.Contains("Ungültige Pausenzeit.", WorkoutValidator.Validate(w));
        w.PausedSeconds = -1;
        Assert.Contains("Ungültige Pausenzeit.", WorkoutValidator.Validate(w));

        var clone = ModelCloning.Clone(new Workout { StartedAt = start, PausedAt = start.AddMinutes(3), PausedSeconds = 60 });
        Assert.Equal((start.AddMinutes(3), 60), (clone.PausedAt!.Value, clone.PausedSeconds));
    }

    [Fact]
    public void Rest_timer_freezes_while_paused()
    {
        var time = new FakeTime(new DateTime(2026, 11, 26, 18, 0, 0));
        var t = new RestTimer(time);
        t.Start(90);
        time.Now = time.Now.AddSeconds(30);
        t.Pause();
        time.Now = time.Now.AddMinutes(5);
        Assert.True(t.IsPaused);
        Assert.Equal(TimeSpan.FromSeconds(60), t.Remaining);
        Assert.False(t.IsFinished);
        t.Adjust(15);
        Assert.Equal(TimeSpan.FromSeconds(75), t.Remaining);
        t.Resume();
        time.Now = time.Now.AddSeconds(25);
        Assert.False(t.IsPaused);
        Assert.Equal(TimeSpan.FromSeconds(50), t.Remaining);
        t.Pause();
        t.Start(60); // a new rest is never paused
        Assert.False(t.IsPaused);
    }
}

public class PausedRestRestoreTests
{
    [Fact]
    public void A_paused_rest_survives_a_reload_with_its_remaining_time()
    {
        var time = new FakeTime(new DateTime(2026, 11, 26, 18, 0, 0));
        var t = new RestTimer(time);
        t.Restore(new DateTimeOffset(time.Now.AddSeconds(-500), TimeSpan.Zero), 120, TimeSpan.FromSeconds(70));
        Assert.True(t.IsPaused);
        Assert.Equal(TimeSpan.FromSeconds(70), t.Remaining);
        t.Resume();
        Assert.Equal(TimeSpan.FromSeconds(70), t.Remaining);
    }
}
