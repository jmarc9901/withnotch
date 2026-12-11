using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using WithNotch.Core;
using WithNotch.Core.Models;
using WithNotch.Infrastructure;

namespace WithNotch.ViewModels;

/// <summary>Ajustes en vivo, persistidos y aplicados inmediatamente.</summary>
public sealed class SettingsViewModel : ObservableObject
{
    private readonly SettingsStore _settings;
    private readonly ThemeService _theme;
    private readonly StartupService _startup;
    private readonly NotificationService _notifications;
    private readonly ClipboardService _clipboard;
    private readonly PomodoroViewModel _pomodoro;
    private string _apiPortText;

    public SettingsViewModel(
        SettingsStore settings,
        ThemeService theme,
        StartupService startup,
        NotificationService notifications,
        ClipboardService clipboard,
        PomodoroViewModel pomodoro)
    {
        _settings = settings;
        _theme = theme;
        _startup = startup;
        _notifications = notifications;
        _clipboard = clipboard;
        _pomodoro = pomodoro;

        settings.Settings.StartWithWindows = startup.IsEnabled();
        _apiPortText = settings.Settings.ApiPort.ToString();

        Accents = ThemeService.Presets;
        Monitors = MonitorService.GetMonitors();
        Hotkeys = HotkeyService.Bindings;

        ApplyApiCommand = new RelayCommand(ApplyApiPort);
        CopyEndpointCommand = new RelayCommand(CopyEndpoint);
        SetAccentCommand = new RelayCommand(SetAccent);
        OpenDataFolderCommand = new RelayCommand(() => OpenPath(AppPaths.Root));
        OpenLogsCommand = new RelayCommand(() => OpenPath(AppPaths.Logs));
        OpenDownloadsCommand = new RelayCommand(() => OpenPath(AppPaths.Downloads));
        OpenCreatorCommand = new RelayCommand(() => OpenUrl("https://linktr.ee/iam_jmarc"));
        ResetCommand = new RelayCommand(ResetSettings);
        OpenColorSettingsCommand = new RelayCommand(() => OpenUrl("ms-settings:easeofaccess-colorfilter"));
    }

    public Action<int>? RestartApiRequested { get; set; }
    public Action? StopApiRequested { get; set; }
    public Action? RepositionRequested { get; set; }

    public IReadOnlyList<AccentPreset> Accents { get; }
    public IReadOnlyList<MonitorOption> Monitors { get; }
    public IReadOnlyList<HotkeyBinding> Hotkeys { get; }

    public RelayCommand ApplyApiCommand { get; }
    public RelayCommand CopyEndpointCommand { get; }
    public RelayCommand SetAccentCommand { get; }
    public RelayCommand OpenDataFolderCommand { get; }
    public RelayCommand OpenLogsCommand { get; }
    public RelayCommand OpenDownloadsCommand { get; }
    public RelayCommand OpenCreatorCommand { get; }
    public RelayCommand ResetCommand { get; }
    public RelayCommand OpenColorSettingsCommand { get; }

    public string Version
    {
        get
        {
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            return version is null ? "1.0.0" : $"{version.Major}.{version.Minor}.{version.Build}";
        }
    }

    public AccentPreset SelectedAccent
    {
        get => Accents.FirstOrDefault(accent => accent.Key == _settings.Settings.Accent) ?? Accents[0];
        set
        {
            if (value is null || value.Key == _settings.Settings.Accent)
            {
                return;
            }

            _settings.Settings.Accent = value.Key;
            _theme.ApplyAccent(value.Key);
            _settings.ScheduleSave();
            OnPropertyChanged();
        }
    }

    public MonitorOption? SelectedMonitor
    {
        get => Monitors.FirstOrDefault(monitor => monitor.DeviceName == _settings.Settings.MonitorDeviceName)
               ?? Monitors.FirstOrDefault(monitor => monitor.IsPrimary)
               ?? Monitors.FirstOrDefault();
        set
        {
            if (value is null)
            {
                return;
            }

            _settings.Settings.MonitorDeviceName = value.IsPrimary ? string.Empty : value.DeviceName;
            _settings.ScheduleSave();
            RepositionRequested?.Invoke();
            OnPropertyChanged();
        }
    }

    public double GlassOpacity
    {
        get => _settings.Settings.GlassOpacity;
        set
        {
            var clamped = Math.Clamp(value, 0.55, 0.98);
            if (Math.Abs(clamped - _settings.Settings.GlassOpacity) < 0.001)
            {
                return;
            }

            _settings.Settings.GlassOpacity = clamped;
            _theme.ApplyGlassOpacity(clamped);
            _settings.ScheduleSave();
            OnPropertyChanged();
            OnPropertyChanged(nameof(GlassOpacityText));
        }
    }

    public string GlassOpacityText => $"{Math.Round(GlassOpacity * 100):0}%";

    public bool AnimationsEnabled
    {
        get => _settings.Settings.AnimationsEnabled;
        set
        {
            if (SetSetting(value, _settings.Settings.AnimationsEnabled, v => _settings.Settings.AnimationsEnabled = v))
            {
                OnPropertyChanged();
            }
        }
    }

    public bool AutoHideFullscreen
    {
        get => _settings.Settings.AutoHideFullscreen;
        set
        {
            if (SetSetting(value, _settings.Settings.AutoHideFullscreen, v => _settings.Settings.AutoHideFullscreen = v))
            {
                OnPropertyChanged();
            }
        }
    }

    public bool StartExpanded
    {
        get => _settings.Settings.StartExpanded;
        set
        {
            if (SetSetting(value, _settings.Settings.StartExpanded, v => _settings.Settings.StartExpanded = v))
            {
                OnPropertyChanged();
            }
        }
    }

    public bool SystemToasts
    {
        get => _settings.Settings.SystemToasts;
        set
        {
            if (SetSetting(value, _settings.Settings.SystemToasts, v => _settings.Settings.SystemToasts = v))
            {
                OnPropertyChanged();
            }
        }
    }

    public bool StartWithWindows
    {
        get => _settings.Settings.StartWithWindows;
        set
        {
            if (value == _settings.Settings.StartWithWindows)
            {
                return;
            }

            if (!_startup.SetEnabled(value))
            {
                _notifications.Show(
                    "No se pudo cambiar el arranque",
                    "Windows bloqueó el registro. Ejecuta WithNotch sin restricciones e inténtalo de nuevo.",
                    "Ajustes",
                    NotificationLevel.Warning);
                OnPropertyChanged();
                return;
            }

            _settings.Settings.StartWithWindows = value;
            _settings.ScheduleSave();
            OnPropertyChanged();
        }
    }

    public bool ApiEnabled
    {
        get => _settings.Settings.ApiEnabled;
        set
        {
            if (value == _settings.Settings.ApiEnabled)
            {
                return;
            }

            _settings.Settings.ApiEnabled = value;
            _settings.ScheduleSave();
            OnPropertyChanged();
            OnPropertyChanged(nameof(ApiStateText));
            OnPropertyChanged(nameof(ApiStateBrush));

            if (value)
            {
                RestartApiRequested?.Invoke(_settings.Settings.ApiPort);
            }
            else
            {
                StopApiRequested?.Invoke();
            }
        }
    }

    public string ApiPortText
    {
        get => _apiPortText;
        set => SetProperty(ref _apiPortText, value);
    }

    /// <summary>Token exigido en la cabecera <c>X-WithNotch-Token</c>. Vacío desactiva la protección.</summary>
    public string ApiToken
    {
        get => _settings.Settings.ApiToken ?? string.Empty;
        set
        {
            var token = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            if (string.Equals(token, _settings.Settings.ApiToken, StringComparison.Ordinal))
            {
                return;
            }

            _settings.Settings.ApiToken = token;
            _settings.ScheduleSave();
            OnPropertyChanged();
            OnPropertyChanged(nameof(ApiTokenStateText));
        }
    }

    public string ApiTokenStateText => string.IsNullOrEmpty(_settings.Settings.ApiToken)
        ? "Sin token: cualquier proceso local puede usar la API."
        : "Protegida: envía X-WithNotch-Token en cada petición.";

    public string ApiEndpoint => $"http://127.0.0.1:{_settings.Settings.ApiPort}/notify";

    public string ApiStateText => ApiEnabled
        ? $"Activa en 127.0.0.1:{_settings.Settings.ApiPort}"
        : "Desactivada";

    public Brush ApiStateBrush => ApiEnabled
        ? Frozen("#FF4ADE80")
        : Frozen("#FF8C95A6");

    private static Brush Frozen(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }

    public double PomodoroFocusMinutes
    {
        get => _settings.Settings.PomodoroFocusMinutes;
        set
        {
            var minutes = (int)Math.Round(Math.Clamp(value, 1, 180));
            if (minutes == _settings.Settings.PomodoroFocusMinutes)
            {
                return;
            }

            _settings.Settings.PomodoroFocusMinutes = minutes;
            _pomodoro.ApplySettings();
            _settings.ScheduleSave();
            OnPropertyChanged();
        }
    }

    public double PomodoroBreakMinutes
    {
        get => _settings.Settings.PomodoroBreakMinutes;
        set
        {
            var minutes = (int)Math.Round(Math.Clamp(value, 1, 60));
            if (minutes == _settings.Settings.PomodoroBreakMinutes)
            {
                return;
            }

            _settings.Settings.PomodoroBreakMinutes = minutes;
            _pomodoro.ApplySettings();
            _settings.ScheduleSave();
            OnPropertyChanged();
        }
    }

    public double PomodoroLongBreakMinutes
    {
        get => _settings.Settings.PomodoroLongBreakMinutes;
        set
        {
            var minutes = (int)Math.Round(Math.Clamp(value, 1, 120));
            if (minutes == _settings.Settings.PomodoroLongBreakMinutes)
            {
                return;
            }

            _settings.Settings.PomodoroLongBreakMinutes = minutes;
            _pomodoro.ApplySettings();
            _settings.ScheduleSave();
            OnPropertyChanged();
        }
    }

    public double PomodoroSessionsBeforeLongBreak
    {
        get => _settings.Settings.PomodoroSessionsBeforeLongBreak;
        set
        {
            var sessions = (int)Math.Round(Math.Clamp(value, 2, 12));
            if (sessions == _settings.Settings.PomodoroSessionsBeforeLongBreak)
            {
                return;
            }

            _settings.Settings.PomodoroSessionsBeforeLongBreak = sessions;
            _pomodoro.ApplySettings();
            _settings.ScheduleSave();
            OnPropertyChanged();
        }
    }

    public bool PomodoroAutoStartNext
    {
        get => _settings.Settings.PomodoroAutoStartNext;
        set
        {
            if (SetSetting(value, _settings.Settings.PomodoroAutoStartNext, v => _settings.Settings.PomodoroAutoStartNext = v))
            {
                _pomodoro.ApplySettings();
                OnPropertyChanged();
            }
        }
    }

    public bool ClipboardCapture
    {
        get => _settings.Settings.ClipboardCapture;
        set
        {
            if (value == _settings.Settings.ClipboardCapture)
            {
                return;
            }

            _settings.Settings.ClipboardCapture = value;
            _clipboard.SetCaptureEnabled(value);
            _settings.ScheduleSave();
            OnPropertyChanged();
        }
    }

    public bool ClipboardPersistPinned
    {
        get => _settings.Settings.ClipboardPersistPinned;
        set
        {
            if (SetSetting(value, _settings.Settings.ClipboardPersistPinned, v => _settings.Settings.ClipboardPersistPinned = v))
            {
                OnPropertyChanged();
            }
        }
    }

    public double ClipboardLimit
    {
        get => _settings.Settings.ClipboardLimit;
        set
        {
            var limit = (int)Math.Round(Math.Clamp(value, 5, 100));
            if (limit == _settings.Settings.ClipboardLimit)
            {
                return;
            }

            _settings.Settings.ClipboardLimit = limit;
            _settings.ScheduleSave();
            OnPropertyChanged();
        }
    }

    private bool SetSetting(bool value, bool current, Action<bool> apply)
    {
        if (value == current)
        {
            return false;
        }

        apply(value);
        _settings.ScheduleSave();
        return true;
    }

    private void SetAccent(object? parameter)
    {
        var preset = parameter switch
        {
            AccentPreset accent => accent,
            string key => Accents.FirstOrDefault(accent => accent.Key.Equals(key, StringComparison.OrdinalIgnoreCase)),
            _ => null
        };

        if (preset is not null)
        {
            SelectedAccent = preset;
        }
    }

    private void ApplyApiPort()
    {
        if (!int.TryParse(ApiPortText, out var port) || port is < 1024 or > 65535)
        {
            _notifications.Show(
                "Puerto no válido",
                "Usa un puerto entre 1024 y 65535.",
                "API",
                NotificationLevel.Warning);
            ApiPortText = _settings.Settings.ApiPort.ToString();
            return;
        }

        _settings.Settings.ApiPort = port;
        _settings.ScheduleSave();
        OnPropertyChanged(nameof(ApiEndpoint), nameof(ApiStateText));
        ApiPortText = port.ToString();

        if (ApiEnabled)
        {
            RestartApiRequested?.Invoke(port);
        }

        _notifications.Show("API actualizada", $"Escuchando en 127.0.0.1:{port}", "API", NotificationLevel.Success);
    }

    private void CopyEndpoint()
    {
        try
        {
            Clipboard.SetText(ApiEndpoint);
            _notifications.Show("Endpoint copiado", ApiEndpoint, "API", NotificationLevel.Info);
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo copiar el endpoint: {ex.Message}");
        }
    }

    private void ResetSettings()
    {
        var value = _settings.Settings;
        var defaults = new AppSettings();

        value.Accent = defaults.Accent;
        value.GlassOpacity = defaults.GlassOpacity;
        value.AnimationsEnabled = defaults.AnimationsEnabled;
        value.AutoHideFullscreen = defaults.AutoHideFullscreen;
        value.StartExpanded = defaults.StartExpanded;
        value.SystemToasts = defaults.SystemToasts;
        value.MonitorDeviceName = string.Empty;
        value.PomodoroFocusMinutes = defaults.PomodoroFocusMinutes;
        value.PomodoroBreakMinutes = defaults.PomodoroBreakMinutes;
        value.PomodoroLongBreakMinutes = defaults.PomodoroLongBreakMinutes;
        value.PomodoroSessionsBeforeLongBreak = defaults.PomodoroSessionsBeforeLongBreak;
        value.PomodoroAutoStartNext = defaults.PomodoroAutoStartNext;
        value.ClipboardCapture = defaults.ClipboardCapture;
        value.ClipboardPersistPinned = defaults.ClipboardPersistPinned;
        value.ClipboardLimit = defaults.ClipboardLimit;

        _startup.SetEnabled(false);
        value.StartWithWindows = false;
        _theme.Apply(value);
        _clipboard.SetCaptureEnabled(value.ClipboardCapture);
        _pomodoro.ApplySettings();
        _apiPortText = value.ApiPort.ToString();
        _settings.ScheduleSave();
        RepositionRequested?.Invoke();
        OnPropertyChanged(string.Empty);
        _notifications.Show("Ajustes restablecidos", "La apariencia y el comportamiento volvieron a sus valores originales.", "Ajustes", NotificationLevel.Success);
    }

    private static void OpenPath(string path)
    {
        try
        {
            if (Directory.Exists(path) || File.Exists(path))
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo abrir {path}: {ex.Message}");
        }
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo abrir {url}: {ex.Message}");
        }
    }
}
