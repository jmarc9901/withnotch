using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Media;
using System.Windows.Threading;
using WithNotch.Core;
using WithNotch.Core.Engines;
using WithNotch.Core.Models;
using WithNotch.Core.Utilities;
using WithNotch.Infrastructure;

namespace WithNotch.ViewModels;

public sealed class TimerItemViewModel
{
    private readonly Action<TimerItemViewModel> _remove;

    public TimerItemViewModel(CountdownTimer timer, Action<TimerItemViewModel> remove)
    {
        Timer = timer;
        _remove = remove;
        ToggleCommand = new RelayCommand(timer.Toggle);
        ResetCommand = new RelayCommand(timer.Reset);
        RemoveCommand = new RelayCommand(() => _remove(this));
    }

    public CountdownTimer Timer { get; }
    public RelayCommand ToggleCommand { get; }
    public RelayCommand ResetCommand { get; }
    public RelayCommand RemoveCommand { get; }
}

/// <summary>Temporizadores múltiples con notificación y peek al terminar.</summary>
public sealed class TimersViewModel : ObservableObject, IDisposable
{
    private readonly NotificationService _notifications;
    private readonly DispatcherTimer _ticker;
    private DateTimeOffset _lastTick = DateTimeOffset.Now;
    private int _newMinutes = 10;
    private string _newLabel = string.Empty;

    public TimersViewModel(NotificationService notifications)
    {
        _notifications = notifications;
        QuickTimerCommand = new RelayCommand(parameter => AddQuick(parameter));
        AddTimerCommand = new RelayCommand(AddFromForm);
        _ticker = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _ticker.Tick += (_, _) => Tick();
        _ticker.Start();
    }

    public ObservableCollection<TimerItemViewModel> Timers { get; } = new();

    public event EventHandler<PeekRequest>? PeekRequested;

    public RelayCommand QuickTimerCommand { get; }
    public RelayCommand AddTimerCommand { get; }

    public int NewMinutes
    {
        get => _newMinutes;
        set => SetProperty(ref _newMinutes, Math.Clamp(value, 1, 1440));
    }

    public string NewLabel
    {
        get => _newLabel;
        set => SetProperty(ref _newLabel, value ?? string.Empty);
    }

    public bool HasTimers => Timers.Count > 0;

    public string CountText => Timers.Count == 0
        ? "Sin temporizadores activos"
        : $"{Timers.Count} temporizador{(Timers.Count == 1 ? string.Empty : "es")}";

    public bool AddTimer(string label, int seconds, bool start = true)
    {
        if (Timers.Count >= 8)
        {
            _notifications.Show(
                "Demasiados temporizadores",
                "Elimina uno antes de crear otro.",
                "Temporizadores",
                NotificationLevel.Warning);
            return false;
        }

        if (seconds <= 0)
        {
            return false;
        }

        var timer = new CountdownTimer(string.IsNullOrWhiteSpace(label) ? "Temporizador" : label, seconds);
        var vm = new TimerItemViewModel(timer, RemoveTimer);
        timer.Completed += (_, _) => OnCompleted(timer);
        if (start)
        {
            timer.Start();
        }

        Timers.Insert(0, vm);
        OnPropertyChanged(nameof(HasTimers), nameof(CountText));
        return true;
    }

    private void AddQuick(object? parameter)
    {
        if (!double.TryParse(parameter?.ToString(), out var minutes) || minutes <= 0)
        {
            minutes = 5;
        }

        var seconds = (int)Math.Round(minutes * 60);
        AddTimer($"Temporizador · {(minutes >= 1 ? $"{minutes:0.#} min" : $"{seconds} s")}", seconds);
    }

    private void AddFromForm()
    {
        AddTimer(string.IsNullOrWhiteSpace(NewLabel) ? $"{NewMinutes} min" : NewLabel, NewMinutes * 60);
        NewLabel = string.Empty;
    }

    private void RemoveTimer(TimerItemViewModel item)
    {
        Timers.Remove(item);
        OnPropertyChanged(nameof(HasTimers), nameof(CountText));
    }

    private void OnCompleted(CountdownTimer timer)
    {
        SystemSounds.Asterisk.Play();
        _notifications.Show(
            "Temporizador finalizado",
            timer.Label,
            "Temporizadores",
            NotificationLevel.Success);
        PeekRequested?.Invoke(this, new PeekRequest("\uE823", "Temporizador finalizado", timer.Label));
    }

    private void Tick()
    {
        var now = DateTimeOffset.Now;
        var elapsed = now - _lastTick;
        if (elapsed.TotalSeconds < 1)
        {
            return;
        }

        var seconds = (int)elapsed.TotalSeconds;
        _lastTick = _lastTick.AddSeconds(seconds);
        foreach (var timer in Timers.ToList())
        {
            timer.Timer.Tick(seconds);
        }
    }

    public void Dispose() => _ticker.Stop();
}

/// <summary>Pomodoro con fases, ciclos y notificaciones.</summary>
public sealed class PomodoroViewModel : ObservableObject, IDisposable
{
    private readonly SettingsStore _settings;
    private readonly NotificationService _notifications;
    private readonly DispatcherTimer _ticker;
    private DateTimeOffset _lastTick = DateTimeOffset.Now;

    public PomodoroViewModel(SettingsStore settings, NotificationService notifications)
    {
        _settings = settings;
        _notifications = notifications;
        var value = settings.Settings;
        Engine = new PomodoroEngine(
            value.PomodoroFocusMinutes,
            value.PomodoroBreakMinutes,
            value.PomodoroLongBreakMinutes,
            value.PomodoroSessionsBeforeLongBreak);

        Engine.PhaseCompleted += OnPhaseCompleted;
        Engine.PropertyChanged += (_, args) =>
        {
            if (!string.IsNullOrEmpty(args.PropertyName))
            {
                OnPropertyChanged(args.PropertyName);
                if (args.PropertyName == nameof(PomodoroEngine.IsRunning))
                {
                    OnPropertyChanged(nameof(StartPauseGlyph));
                }
            }
        };

        ToggleCommand = new RelayCommand(Engine.Toggle);
        SkipCommand = new RelayCommand(() =>
        {
            Engine.Skip();
            _lastTick = DateTimeOffset.Now;
        });
        ResetCommand = new RelayCommand(() =>
        {
            Engine.Reset();
            _lastTick = DateTimeOffset.Now;
        });

        _ticker = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _ticker.Tick += (_, _) => Tick();
        _ticker.Start();
    }

    public PomodoroEngine Engine { get; }
    public RelayCommand ToggleCommand { get; }
    public RelayCommand SkipCommand { get; }
    public RelayCommand ResetCommand { get; }

    public event EventHandler<PeekRequest>? PeekRequested;

    public bool AutoStartNext => _settings.Settings.PomodoroAutoStartNext;

    public string RemainingText => Engine.RemainingText;
    public string PhaseText => Engine.PhaseText;
    public string PhaseHint => Engine.PhaseHint;
    public string StatusText => Engine.StatusText;
    public string CycleText => Engine.CycleText;
    public double Progress => Engine.Progress;
    public bool IsRunning => Engine.IsRunning;
    public bool IsPaused => Engine.IsPaused;
    public int RemainingSeconds => Engine.RemainingSeconds;
    public int CompletedFocusSessions => Engine.CompletedFocusSessions;
    public int FocusMinutes => Engine.FocusMinutes;
    public int BreakMinutes => Engine.BreakMinutes;
    public int LongBreakMinutes => Engine.LongBreakMinutes;
    public string StartPauseGlyph => Engine.IsRunning ? "\uE769" : "\uE768";

    public void ApplySettings()
    {
        var value = _settings.Settings;
        Engine.FocusMinutes = value.PomodoroFocusMinutes;
        Engine.BreakMinutes = value.PomodoroBreakMinutes;
        Engine.LongBreakMinutes = value.PomodoroLongBreakMinutes;
        Engine.SessionsBeforeLongBreak = value.PomodoroSessionsBeforeLongBreak;
        OnPropertyChanged(nameof(AutoStartNext));
    }

    private void Tick()
    {
        var now = DateTimeOffset.Now;
        var elapsed = now - _lastTick;
        if (elapsed.TotalSeconds < 1)
        {
            return;
        }

        var seconds = (int)elapsed.TotalSeconds;
        _lastTick = _lastTick.AddSeconds(seconds);
        Engine.Tick(seconds);
    }

    private void OnPhaseCompleted(object? sender, PomodoroPhaseCompletedEventArgs args)
    {
        if (!args.WasSkipped)
        {
            SystemSounds.Asterisk.Play();
            if (args.CompletedPhase == PomodoroPhase.Focus)
            {
                var breakMinutes = args.NextPhase == PomodoroPhase.LongBreak
                    ? Engine.LongBreakMinutes
                    : Engine.BreakMinutes;
                _notifications.Show(
                    "Enfoque completado",
                    $"Toma una pausa de {breakMinutes} min. Llevas {args.CompletedFocusSessions} sesiones.",
                    "Pomodoro",
                    NotificationLevel.Success);
                PeekRequested?.Invoke(this, new PeekRequest(
                    "\uE823",
                    "Enfoque completado",
                    $"Pausa de {breakMinutes} min"));
            }
            else
            {
                _notifications.Show(
                    "Pausa terminada",
                    "Vuelve al enfoque cuando estés listo.",
                    "Pomodoro",
                    NotificationLevel.Info);
                PeekRequested?.Invoke(this, new PeekRequest(
                    "\uE768",
                    "Pausa terminada",
                    "Hora de concentrarse"));
            }
        }

        if (AutoStartNext && !args.WasSkipped)
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            dispatcher.BeginInvoke(Engine.Start);
        }
    }

    public void Dispose() => _ticker.Stop();
}

/// <summary>Descargas detectadas con apertura directa.</summary>
public sealed class DownloadsViewModel : ObservableObject, IDisposable
{
    private readonly DownloadMonitorService _monitor;
    private readonly NotificationService _notifications;

    public DownloadsViewModel(DownloadMonitorService monitor, NotificationService notifications)
    {
        _monitor = monitor;
        _notifications = notifications;
        _monitor.Completed += OnCompleted;
        _monitor.Active.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasActive), nameof(ActiveCountText));
        _monitor.Recent.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasRecent));

        OpenFolderCommand = new RelayCommand(OpenFolder);
        OpenFileCommand = new RelayCommand(parameter => OpenFile(parameter as DownloadItem));
        CopyPathCommand = new RelayCommand(parameter => CopyPath(parameter as DownloadItem));
    }

    public ObservableCollection<DownloadItem> Active => _monitor.Active;
    public ObservableCollection<DownloadItem> Recent => _monitor.Recent;
    public string DownloadsPath => _monitor.DownloadsPath;
    public bool HasActive => Active.Count > 0;
    public bool HasRecent => Recent.Count > 0;
    public string ActiveCountText => Active.Count == 0 ? "No hay descargas en curso" : $"{Active.Count} en curso";

    public RelayCommand OpenFolderCommand { get; }
    public RelayCommand OpenFileCommand { get; }
    public RelayCommand CopyPathCommand { get; }

    public event EventHandler<PeekRequest>? PeekRequested;

    private void OnCompleted(object? sender, DownloadItem item)
    {
        _notifications.Show(
            "Descarga completada",
            item.FileName,
            "Descargas",
            NotificationLevel.Success);
        PeekRequested?.Invoke(this, new PeekRequest("\uE896", "Descarga completada", item.FileName));
    }

    private void OpenFolder()
    {
        try
        {
            if (Directory.Exists(DownloadsPath))
            {
                Process.Start(new ProcessStartInfo(DownloadsPath) { UseShellExecute = true });
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo abrir Descargas: {ex.Message}");
        }
    }

    private static void OpenFile(DownloadItem? item)
    {
        if (item is null)
        {
            return;
        }

        try
        {
            if (File.Exists(item.FilePath))
            {
                Process.Start(new ProcessStartInfo(item.FilePath) { UseShellExecute = true });
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo abrir la descarga: {ex.Message}");
        }
    }

    private static void CopyPath(DownloadItem? item)
    {
        if (item is null)
        {
            return;
        }

        try
        {
            System.Windows.Clipboard.SetText(item.FilePath);
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo copiar la ruta: {ex.Message}");
        }
    }

    public void Dispose() => _monitor.Completed -= OnCompleted;
}

/// <summary>Agrupa temporizadores, pomodoro y descargas.</summary>
public sealed class ToolsViewModel : IDisposable
{
    public ToolsViewModel(SettingsStore settings, NotificationService notifications, DownloadMonitorService downloads)
    {
        Timers = new TimersViewModel(notifications);
        Pomodoro = new PomodoroViewModel(settings, notifications);
        Downloads = new DownloadsViewModel(downloads, notifications);
    }

    public TimersViewModel Timers { get; }
    public PomodoroViewModel Pomodoro { get; }
    public DownloadsViewModel Downloads { get; }

    public void Dispose()
    {
        Timers.Dispose();
        Pomodoro.Dispose();
        Downloads.Dispose();
    }
}
