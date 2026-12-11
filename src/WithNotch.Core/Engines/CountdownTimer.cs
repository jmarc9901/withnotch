using WithNotch.Core.Utilities;

namespace WithNotch.Core.Engines;

public enum TimerStatus
{
    Idle,
    Running,
    Paused,
    Completed
}

/// <summary>Temporizador de cuenta atrás independiente de la interfaz.</summary>
public sealed class CountdownTimer : ObservableObject
{
    private int _remainingSeconds;
    private TimerStatus _status;
    private string _label;

    public CountdownTimer(string label, int totalSeconds)
    {
        _label = string.IsNullOrWhiteSpace(label) ? "Temporizador" : label.Trim();
        TotalSeconds = Math.Clamp(totalSeconds, 1, 24 * 60 * 60);
        _remainingSeconds = TotalSeconds;
    }

    public string Id { get; } = Guid.NewGuid().ToString("N");

    public string Label
    {
        get => _label;
        set => SetProperty(ref _label, value ?? string.Empty);
    }

    public int TotalSeconds { get; }

    public int RemainingSeconds
    {
        get => _remainingSeconds;
        private set
        {
            if (SetProperty(ref _remainingSeconds, value))
            {
                OnPropertyChanged(nameof(RemainingText), nameof(Progress), nameof(IsFinished), nameof(IsRunning));
            }
        }
    }

    public TimerStatus Status
    {
        get => _status;
        private set
        {
            if (SetProperty(ref _status, value))
            {
                OnPropertyChanged(nameof(IsRunning), nameof(IsPaused), nameof(IsFinished), nameof(StatusText));
            }
        }
    }

    public bool IsRunning => Status == TimerStatus.Running;
    public bool IsPaused => Status == TimerStatus.Paused;
    public bool IsFinished => Status == TimerStatus.Completed;

    public string RemainingText => Fmt.Clock(RemainingSeconds);

    public double Progress => TotalSeconds <= 0
        ? 0
        : Math.Clamp(1.0 - (double)RemainingSeconds / TotalSeconds, 0, 1);

    public string StatusText => Status switch
    {
        TimerStatus.Running => "En marcha",
        TimerStatus.Paused => "En pausa",
        TimerStatus.Completed => "Finalizado",
        _ => "Listo"
    };

    public event EventHandler? Completed;

    public void Start()
    {
        if (Status == TimerStatus.Completed || RemainingSeconds <= 0)
        {
            RemainingSeconds = TotalSeconds;
        }

        Status = TimerStatus.Running;
    }

    public void Pause()
    {
        if (Status == TimerStatus.Running)
        {
            Status = TimerStatus.Paused;
        }
    }

    public void Toggle()
    {
        if (Status == TimerStatus.Running)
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
        RemainingSeconds = TotalSeconds;
        Status = TimerStatus.Idle;
    }

    /// <summary>Avanza el reloj. Devuelve true si el temporizador acaba de terminar.</summary>
    public bool Tick(int seconds = 1)
    {
        if (Status != TimerStatus.Running || seconds <= 0)
        {
            return false;
        }

        var next = Math.Max(0, RemainingSeconds - seconds);
        RemainingSeconds = next;
        if (next > 0)
        {
            return false;
        }

        Status = TimerStatus.Completed;
        Completed?.Invoke(this, EventArgs.Empty);
        return true;
    }
}
