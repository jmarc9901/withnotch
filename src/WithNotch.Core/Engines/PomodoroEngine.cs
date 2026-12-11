using WithNotch.Core.Utilities;

namespace WithNotch.Core.Engines;

public enum PomodoroPhase
{
    Focus,
    ShortBreak,
    LongBreak
}

public enum PomodoroStatus
{
    Idle,
    Running,
    Paused
}

public sealed class PomodoroPhaseCompletedEventArgs : EventArgs
{
    public PomodoroPhaseCompletedEventArgs(PomodoroPhase completedPhase, PomodoroPhase nextPhase, bool wasSkipped, int completedFocusSessions)
    {
        CompletedPhase = completedPhase;
        NextPhase = nextPhase;
        WasSkipped = wasSkipped;
        CompletedFocusSessions = completedFocusSessions;
    }

    public PomodoroPhase CompletedPhase { get; }
    public PomodoroPhase NextPhase { get; }
    public bool WasSkipped { get; }
    public int CompletedFocusSessions { get; }
}

/// <summary>Máquina de estados Pomodoro: enfoque, pausa corta y pausa larga.</summary>
public sealed class PomodoroEngine : ObservableObject
{
    private PomodoroPhase _phase = PomodoroPhase.Focus;
    private PomodoroStatus _status = PomodoroStatus.Idle;
    private int _remainingSeconds;
    private int _completedFocusSessions;
    private int _focusMinutes;
    private int _breakMinutes;
    private int _longBreakMinutes;
    private int _sessionsBeforeLongBreak;

    public PomodoroEngine(
        int focusMinutes = 25,
        int breakMinutes = 5,
        int longBreakMinutes = 15,
        int sessionsBeforeLongBreak = 4)
    {
        _focusMinutes = Math.Clamp(focusMinutes, 1, 180);
        _breakMinutes = Math.Clamp(breakMinutes, 1, 60);
        _longBreakMinutes = Math.Clamp(longBreakMinutes, 1, 120);
        _sessionsBeforeLongBreak = Math.Clamp(sessionsBeforeLongBreak, 2, 12);
        _remainingSeconds = _focusMinutes * 60;
    }

    public PomodoroPhase Phase
    {
        get => _phase;
        private set
        {
            if (SetProperty(ref _phase, value))
            {
                OnPropertyChanged(nameof(PhaseText), nameof(PhaseHint), nameof(PhaseSeconds), nameof(Progress));
            }
        }
    }

    public PomodoroStatus Status
    {
        get => _status;
        private set
        {
            if (SetProperty(ref _status, value))
            {
                OnPropertyChanged(nameof(IsRunning), nameof(IsPaused), nameof(StatusText));
            }
        }
    }

    public int RemainingSeconds
    {
        get => _remainingSeconds;
        private set
        {
            if (SetProperty(ref _remainingSeconds, value))
            {
                OnPropertyChanged(nameof(RemainingText), nameof(Progress));
            }
        }
    }

    public int CompletedFocusSessions
    {
        get => _completedFocusSessions;
        private set
        {
            if (SetProperty(ref _completedFocusSessions, value))
            {
                OnPropertyChanged(nameof(CycleText));
            }
        }
    }

    public int FocusMinutes
    {
        get => _focusMinutes;
        set
        {
            if (SetProperty(ref _focusMinutes, Math.Clamp(value, 1, 180)))
            {
                Reconfigure();
            }
        }
    }

    public int BreakMinutes
    {
        get => _breakMinutes;
        set
        {
            if (SetProperty(ref _breakMinutes, Math.Clamp(value, 1, 60)))
            {
                Reconfigure();
            }
        }
    }

    public int LongBreakMinutes
    {
        get => _longBreakMinutes;
        set
        {
            if (SetProperty(ref _longBreakMinutes, Math.Clamp(value, 1, 120)))
            {
                Reconfigure();
            }
        }
    }

    public int SessionsBeforeLongBreak
    {
        get => _sessionsBeforeLongBreak;
        set => SetProperty(ref _sessionsBeforeLongBreak, Math.Clamp(value, 2, 12));
    }

    public bool IsRunning => Status == PomodoroStatus.Running;
    public bool IsPaused => Status == PomodoroStatus.Paused;

    public string RemainingText => Fmt.Clock(RemainingSeconds);

    public double Progress => PhaseSeconds <= 0
        ? 0
        : Math.Clamp(1.0 - (double)RemainingSeconds / PhaseSeconds, 0, 1);

    public int PhaseSeconds => Phase switch
    {
        PomodoroPhase.Focus => FocusMinutes * 60,
        PomodoroPhase.ShortBreak => BreakMinutes * 60,
        _ => LongBreakMinutes * 60
    };

    public string PhaseText => Phase switch
    {
        PomodoroPhase.Focus => "Enfoque",
        PomodoroPhase.ShortBreak => "Pausa corta",
        _ => "Pausa larga"
    };

    public string PhaseHint => Phase switch
    {
        PomodoroPhase.Focus => "Concéntrate en una sola tarea",
        PomodoroPhase.ShortBreak => "Levántate y respira",
        _ => "Desconecta de verdad"
    };

    public string StatusText => Status switch
    {
        PomodoroStatus.Running => "En marcha",
        PomodoroStatus.Paused => "En pausa",
        _ => "Listo"
    };

    public string CycleText => $"Sesión {CompletedFocusSessions % SessionsBeforeLongBreak + (Phase == PomodoroPhase.Focus ? 1 : 0)} de {SessionsBeforeLongBreak}";

    public event EventHandler<PomodoroPhaseCompletedEventArgs>? PhaseCompleted;

    public void Start()
    {
        if (RemainingSeconds <= 0)
        {
            RemainingSeconds = PhaseSeconds;
        }

        if (Status == PomodoroStatus.Idle && Phase == PomodoroPhase.Focus && RemainingSeconds == PhaseSeconds)
        {
            // Primera sesión del ciclo.
            OnPropertyChanged(nameof(CycleText));
        }

        Status = PomodoroStatus.Running;
    }

    public void Pause()
    {
        if (Status == PomodoroStatus.Running)
        {
            Status = PomodoroStatus.Paused;
        }
    }

    public void Toggle()
    {
        if (Status == PomodoroStatus.Running)
        {
            Pause();
        }
        else
        {
            Start();
        }
    }

    public void Reset()
    {
        Phase = PomodoroPhase.Focus;
        CompletedFocusSessions = 0;
        RemainingSeconds = FocusMinutes * 60;
        Status = PomodoroStatus.Idle;
    }

    public void Skip()
    {
        Advance(countFocus: false, wasSkipped: true);
    }

    /// <summary>Avanza el reloj. Devuelve true si cambió de fase.</summary>
    public bool Tick(int seconds = 1)
    {
        if (Status != PomodoroStatus.Running || seconds <= 0)
        {
            return false;
        }

        var next = RemainingSeconds - seconds;
        if (next > 0)
        {
            RemainingSeconds = next;
            return false;
        }

        Advance(countFocus: true, wasSkipped: false);
        return true;
    }

    private void Advance(bool countFocus, bool wasSkipped)
    {
        var completed = Phase;

        if (completed == PomodoroPhase.Focus && countFocus)
        {
            CompletedFocusSessions++;
        }

        PomodoroPhase next;
        if (completed == PomodoroPhase.Focus)
        {
            next = CompletedFocusSessions > 0 && CompletedFocusSessions % SessionsBeforeLongBreak == 0
                ? PomodoroPhase.LongBreak
                : PomodoroPhase.ShortBreak;
        }
        else
        {
            next = PomodoroPhase.Focus;
        }

        Phase = next;
        RemainingSeconds = PhaseSeconds;
        Status = PomodoroStatus.Idle;
        OnPropertyChanged(nameof(CycleText));
        PhaseCompleted?.Invoke(this, new PomodoroPhaseCompletedEventArgs(completed, next, wasSkipped, CompletedFocusSessions));
    }

    private void Reconfigure()
    {
        if (Status == PomodoroStatus.Idle)
        {
            RemainingSeconds = PhaseSeconds;
        }

        OnPropertyChanged(nameof(PhaseSeconds), nameof(Progress), nameof(RemainingText));
    }
}
