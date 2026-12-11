using WithNotch.Core.Engines;

namespace WithNotch.Core.Tests;

public class CountdownTimerTests
{
    [Fact]
    public void Constructor_ClampsValuesAndProvidesDefaults()
    {
        var timer = new CountdownTimer("   ", 0);

        Assert.Equal(1, timer.TotalSeconds);
        Assert.Equal("Temporizador", timer.Label);
        Assert.Equal("00:01", timer.RemainingText);
        Assert.Equal(0, timer.Progress, 3);
        Assert.False(timer.IsRunning);
    }

    [Fact]
    public void StartPauseAndReset_UpdateStatus()
    {
        var timer = new CountdownTimer("Café", 10);

        timer.Start();
        Assert.True(timer.IsRunning);
        Assert.Equal(TimerStatus.Running, timer.Status);

        timer.Pause();
        Assert.True(timer.IsPaused);
        Assert.False(timer.IsRunning);

        timer.Start();
        timer.Reset();
        Assert.Equal(TimerStatus.Idle, timer.Status);
        Assert.Equal(10, timer.RemainingSeconds);
    }

    [Fact]
    public void Tick_CompletesAndRaisesOnCompletion()
    {
        var timer = new CountdownTimer("Prueba", 5);
        var completed = 0;
        timer.Completed += (_, _) => completed++;

        timer.Start();
        Assert.False(timer.Tick(2));
        Assert.Equal(3, timer.RemainingSeconds);
        Assert.Equal(0.4, timer.Progress, 3);

        Assert.True(timer.Tick(5));
        Assert.Equal(0, timer.RemainingSeconds);
        Assert.True(timer.IsFinished);
        Assert.Equal(1, completed);

        Assert.False(timer.Tick());
        Assert.Equal(1, completed);
    }

    [Fact]
    public void Tick_DoesNothingWhenNotRunning()
    {
        var timer = new CountdownTimer("Pausado", 10);
        Assert.False(timer.Tick(3));
        Assert.Equal(10, timer.RemainingSeconds);
    }
}

public class PomodoroEngineTests
{
    private static PomodoroEngine CreateEngine(int sessions = 2) => new(
        focusMinutes: 1,
        breakMinutes: 1,
        longBreakMinutes: 1,
        sessionsBeforeLongBreak: sessions);

    [Fact]
    public void Defaults_StartInFocusPhase()
    {
        var engine = new PomodoroEngine();

        Assert.Equal(PomodoroPhase.Focus, engine.Phase);
        Assert.Equal(PomodoroStatus.Idle, engine.Status);
        Assert.Equal(25 * 60, engine.RemainingSeconds);
        Assert.Equal("Enfoque", engine.PhaseText);
        Assert.Equal("Listo", engine.StatusText);
        Assert.Equal("Sesión 1 de 4", engine.CycleText);
        Assert.Equal(0, engine.Progress, 3);
    }

    [Fact]
    public void CompletingFocus_AdvancesToShortBreak()
    {
        var engine = CreateEngine();
        PomodoroPhaseCompletedEventArgs? args = null;
        engine.PhaseCompleted += (_, e) => args = e;

        engine.Start();
        Assert.True(engine.Tick(60));

        Assert.Equal(PomodoroPhase.ShortBreak, engine.Phase);
        Assert.Equal(1, engine.CompletedFocusSessions);
        Assert.Equal(PomodoroStatus.Idle, engine.Status);
        Assert.NotNull(args);
        Assert.Equal(PomodoroPhase.Focus, args!.CompletedPhase);
        Assert.Equal(PomodoroPhase.ShortBreak, args.NextPhase);
        Assert.False(args.WasSkipped);
    }

    [Fact]
    public void FourthFocusSession_LeadsToLongBreak()
    {
        var engine = CreateEngine(sessions: 2);

        engine.Start();
        engine.Tick(60); // focus 1 -> short break
        engine.Start();
        engine.Tick(60); // short break -> focus
        engine.Start();
        engine.Tick(60); // focus 2 -> long break

        Assert.Equal(PomodoroPhase.LongBreak, engine.Phase);
        Assert.Equal(2, engine.CompletedFocusSessions);
    }

    [Fact]
    public void Skip_DoesNotCountAsCompletedFocus()
    {
        var engine = CreateEngine();
        PomodoroPhaseCompletedEventArgs? args = null;
        engine.PhaseCompleted += (_, e) => args = e;

        engine.Start();
        engine.Skip();

        Assert.Equal(PomodoroPhase.ShortBreak, engine.Phase);
        Assert.Equal(0, engine.CompletedFocusSessions);
        Assert.True(args!.WasSkipped);
        Assert.Equal(PomodoroStatus.Idle, engine.Status);
    }

    [Fact]
    public void Reset_ReturnsToFirstFocus()
    {
        var engine = CreateEngine();
        engine.Start();
        engine.Tick(60);

        engine.Reset();

        Assert.Equal(PomodoroPhase.Focus, engine.Phase);
        Assert.Equal(0, engine.CompletedFocusSessions);
        Assert.Equal(60, engine.RemainingSeconds);
        Assert.Equal(PomodoroStatus.Idle, engine.Status);
    }

    [Fact]
    public void Reconfigure_OnlyChangesIdleCountdown()
    {
        var engine = new PomodoroEngine();
        engine.FocusMinutes = 30;
        Assert.Equal(30 * 60, engine.RemainingSeconds);

        engine.Start();
        engine.Tick(30);
        engine.BreakMinutes = 10;

        Assert.Equal(30 * 60 - 30, engine.RemainingSeconds);
        Assert.Equal(30 * 60, engine.PhaseSeconds);

        engine.Skip();
        Assert.Equal(PomodoroPhase.ShortBreak, engine.Phase);
        Assert.Equal(10 * 60, engine.PhaseSeconds);
    }
}
