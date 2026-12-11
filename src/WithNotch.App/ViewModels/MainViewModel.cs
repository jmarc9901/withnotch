using System.Globalization;
using System.Reflection;
using System.Windows.Threading;
using WithNotch.Core;
using WithNotch.Core.Models;
using WithNotch.Core.Utilities;
using WithNotch.Infrastructure;

namespace WithNotch.ViewModels;

public sealed class MainViewModel : ObservableObject, IWithNotchApi, IDisposable
{
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");
    private readonly NotificationService _notificationService;
    private readonly MediaService _mediaService;
    private readonly AudioService _audioService;
    private readonly ClipboardService _clipboardService;
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _clockTimer;
    private readonly DispatcherTimer _peekTimer;
    private readonly DateTime _startedAt = DateTime.UtcNow;

    private PageKey _selectedPage = PageKey.Home;
    private bool _isExpanded;
    private bool _isHidden;
    private bool _isPeekActive;
    private int _unreadCount;
    private string _clockText = string.Empty;
    private string _dateText = string.Empty;

    public MainViewModel(
        MediaViewModel media,
        VolumeViewModel volume,
        SystemViewModel system,
        ToolsViewModel tools,
        NotesViewModel notes,
        ClipboardViewModel clipboard,
        NotificationsViewModel notifications,
        OverlaysViewModel overlays,
        SettingsViewModel settings,
        NotificationService notificationService,
        MediaService mediaService,
        AudioService audioService,
        ClipboardService clipboardService)
    {
        Media = media;
        Volume = volume;
        System = system;
        Tools = tools;
        Notes = notes;
        Clipboard = clipboard;
        Notifications = notifications;
        Overlays = overlays;
        Settings = settings;

        _notificationService = notificationService;
        _mediaService = mediaService;
        _audioService = audioService;
        _clipboardService = clipboardService;
        _dispatcher = Dispatcher.CurrentDispatcher;

        NavigateCommand = new RelayCommand(parameter => Navigate(ParsePage(parameter)));
        ToggleExpandedCommand = new RelayCommand(() => IsExpanded = !IsExpanded);
        CollapseCommand = new RelayCommand(() => IsExpanded = false);
        ExpandCommand = new RelayCommand(() => IsExpanded = true);
        TogglePomodoroCommand = new RelayCommand(Tools.Pomodoro.Engine.Toggle);
        ToggleGameCommand = new RelayCommand(() => Overlays.GameEnabled = !Overlays.GameEnabled);
        ToggleSpotlightCommand = new RelayCommand(() => Overlays.SpotlightEnabled = !Overlays.SpotlightEnabled);

        _notificationService.Added += OnNotificationAdded;
        _mediaService.TrackChanged += OnTrackChanged;
        _audioService.MasterVolumeChanged += OnMasterVolumeChanged;
        _clipboardService.Captured += OnClipboardCaptured;
        Tools.Timers.PeekRequested += OnPeekRequested;
        Tools.Pomodoro.PeekRequested += OnPeekRequested;
        Tools.Downloads.PeekRequested += OnPeekRequested;

        _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += (_, _) => UpdateClock();
        _clockTimer.Start();
        UpdateClock();

        _peekTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4.2) };
        _peekTimer.Tick += (_, _) => ClearPeek();
    }

    public MediaViewModel Media { get; }
    public VolumeViewModel Volume { get; }
    public SystemViewModel System { get; }
    public ToolsViewModel Tools { get; }
    public NotesViewModel Notes { get; }
    public ClipboardViewModel Clipboard { get; }
    public NotificationsViewModel Notifications { get; }
    public OverlaysViewModel Overlays { get; }
    public SettingsViewModel Settings { get; }
    public PeekState Peek { get; } = new();

    public RelayCommand NavigateCommand { get; }
    public RelayCommand ToggleExpandedCommand { get; }
    public RelayCommand CollapseCommand { get; }
    public RelayCommand ExpandCommand { get; }
    public RelayCommand TogglePomodoroCommand { get; }
    public RelayCommand ToggleGameCommand { get; }
    public RelayCommand ToggleSpotlightCommand { get; }

    public PageKey SelectedPage
    {
        get => _selectedPage;
        private set
        {
            if (!SetProperty(ref _selectedPage, value))
            {
                return;
            }

            OnPropertyChanged(nameof(PageTitle), nameof(PageSubtitle));
            if (value == PageKey.Activity)
            {
                UnreadCount = 0;
                Notifications.MarkSeen();
            }
        }
    }

    public string PageTitle => SelectedPage switch
    {
        PageKey.Home => "Inicio",
        PageKey.Media => "Multimedia",
        PageKey.System => "Sistema",
        PageKey.Tools => "Herramientas",
        PageKey.Notes => "Notas",
        PageKey.Clipboard => "Portapapeles",
        PageKey.Overlays => "Overlays",
        PageKey.Activity => "Actividad",
        _ => "Ajustes"
    };

    public string PageSubtitle => SelectedPage switch
    {
        PageKey.Home => "Todo lo importante, de un vistazo",
        PageKey.Media => "Reproductor global y mezclador por aplicación",
        PageKey.System => "Rendimiento, red y batería en tiempo real",
        PageKey.Tools => "Temporizadores, pomodoro y descargas",
        PageKey.Notes => "Ideas que se guardan solas",
        PageKey.Clipboard => "Lo último que copiaste, siempre a mano",
        PageKey.Overlays => "Crosshair, HUD y foco accesible",
        PageKey.Activity => "Tu flujo de notificaciones",
        _ => "Haz WithNotch tuyo"
    };

    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (!SetProperty(ref _isExpanded, value))
            {
                return;
            }

            if (value)
            {
                ClearPeek();
            }

            OnPropertyChanged(nameof(IsCollapsed));
        }
    }

    public bool IsCollapsed => !IsExpanded;

    public bool IsHidden
    {
        get => _isHidden;
        private set
        {
            if (!SetProperty(ref _isHidden, value))
            {
                return;
            }

            if (value)
            {
                IsExpanded = false;
                ClearPeek();
            }
        }
    }

    public bool IsPeekActive
    {
        get => _isPeekActive;
        private set => SetProperty(ref _isPeekActive, value);
    }

    public int UnreadCount
    {
        get => _unreadCount;
        private set
        {
            if (SetProperty(ref _unreadCount, value))
            {
                OnPropertyChanged(nameof(HasUnread), nameof(UnreadBadgeText));
            }
        }
    }

    public bool HasUnread => UnreadCount > 0;

    public string UnreadBadgeText => UnreadCount > 9 ? "9+" : UnreadCount.ToString();

    public string ClockText
    {
        get => _clockText;
        private set => SetProperty(ref _clockText, value);
    }

    public string DateText
    {
        get => _dateText;
        private set => SetProperty(ref _dateText, value);
    }

    public string Version
    {
        get
        {
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            return version is null ? "1.0.0" : $"{version.Major}.{version.Minor}.{version.Build}";
        }
    }

    public void Navigate(PageKey page)
    {
        SelectedPage = page;
        IsExpanded = true;
        if (page == PageKey.Activity)
        {
            UnreadCount = 0;
        }
    }

    public void OpenNewNote()
    {
        Navigate(PageKey.Notes);
        Notes.NewNote();
    }

    public void ToggleIsland() => IsExpanded = !IsExpanded;

    public void SetHidden(bool hidden) => IsHidden = hidden;

    public void Notify(string title, string body, string source = "WithNotch", NotificationLevel level = NotificationLevel.Info)
        => _notificationService.Show(title, body, source, level);

    public void Announce(PeekRequest request) => ShowPeek(request);

    public void ClearPeek()
    {
        _peekTimer.Stop();
        IsPeekActive = false;
    }

    private void ShowPeek(PeekRequest request)
    {
        if (IsExpanded || IsHidden)
        {
            return;
        }

        Peek.Icon = request.Icon;
        Peek.Title = request.Title;
        Peek.Subtitle = Fmt.Truncate(Fmt.OneLine(request.Subtitle), 72);
        Peek.Value = request.Value;
        IsPeekActive = true;
        _peekTimer.Stop();
        _peekTimer.Start();
    }

    private void OnPeekRequested(object? sender, PeekRequest request) => ShowPeek(request);

    private void OnNotificationAdded(object? sender, NotificationItem item)
    {
        if (SelectedPage != PageKey.Activity)
        {
            UnreadCount++;
        }

        var icon = item.Level switch
        {
            NotificationLevel.Success => "\uE73E",
            NotificationLevel.Warning => "\uE7BA",
            NotificationLevel.Error => "\uE783",
            _ => "\uE7E7"
        };

        ShowPeek(new PeekRequest(icon, item.Title, item.Body));
    }

    private void OnTrackChanged(object? sender, MediaInfo info)
    {
        if ((DateTime.UtcNow - _startedAt).TotalSeconds < 4)
        {
            return;
        }

        _dispatcher.BeginInvoke(() =>
        {
            var subtitle = string.IsNullOrWhiteSpace(info.Artist) ? info.SourceApp : $"{info.Artist} · {info.SourceApp}";
            ShowPeek(new PeekRequest("\uE8D6", info.Title, subtitle));
        });
    }

    private void OnMasterVolumeChanged(object? sender, double value)
    {
        _dispatcher.BeginInvoke(() =>
        {
            var subtitle = Volume.IsMuted ? "Silenciado" : Volume.DeviceName;
            ShowPeek(new PeekRequest("\uE767", $"Volumen {Math.Round(value):0}%", subtitle, value));
        });
    }

    private void OnClipboardCaptured(object? sender, ClipboardEntry entry)
    {
        ShowPeek(new PeekRequest("\uE77F", "Copiado al portapapeles", entry.Preview));
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        ClockText = now.ToString("HH:mm", Spanish);
        var date = now.ToString("ddd, d MMM", Spanish);
        DateText = date.Length > 0 ? char.ToUpper(date[0], Spanish) + date[1..] : date;
    }

    private static PageKey ParsePage(object? parameter)
    {
        return parameter switch
        {
            PageKey page => page,
            string text when Enum.TryParse<PageKey>(text, ignoreCase: true, out var parsed) => parsed,
            _ => PageKey.Home
        };
    }

    public void Dispose()
    {
        _clockTimer.Stop();
        _peekTimer.Stop();
        _notificationService.Added -= OnNotificationAdded;
        _mediaService.TrackChanged -= OnTrackChanged;
        _audioService.MasterVolumeChanged -= OnMasterVolumeChanged;
        _clipboardService.Captured -= OnClipboardCaptured;
        Tools.Timers.PeekRequested -= OnPeekRequested;
        Tools.Pomodoro.PeekRequested -= OnPeekRequested;
        Tools.Downloads.PeekRequested -= OnPeekRequested;
    }

    // ---- API local ----

    string IWithNotchApi.Version => Version;

    void IWithNotchApi.Notify(string title, string body, string source, NotificationLevel level)
    {
        _dispatcher.BeginInvoke(() => _notificationService.Show(title, body, source, level));
    }

    bool IWithNotchApi.AddTimer(string label, int seconds)
    {
        return _dispatcher.Invoke(() => Tools.Timers.AddTimer(label, seconds));
    }

    bool IWithNotchApi.Pomodoro(string action)
    {
        return _dispatcher.Invoke(() =>
        {
            switch ((action ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "start":
                case "resume":
                    Tools.Pomodoro.Engine.Start();
                    return true;
                case "pause":
                    Tools.Pomodoro.Engine.Pause();
                    return true;
                case "toggle":
                case "playpause":
                    Tools.Pomodoro.Engine.Toggle();
                    return true;
                case "skip":
                    Tools.Pomodoro.Engine.Skip();
                    return true;
                case "reset":
                    Tools.Pomodoro.Engine.Reset();
                    return true;
                case "status":
                    return true;
                default:
                    return false;
            }
        });
    }

    async Task<bool> IWithNotchApi.MediaAsync(string action, int? positionSeconds)
    {
        switch ((action ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "toggle":
            case "playpause":
                return await _mediaService.TogglePlaybackAsync().ConfigureAwait(false);
            case "play":
                return await _mediaService.PlayAsync().ConfigureAwait(false);
            case "pause":
                return await _mediaService.PauseAsync().ConfigureAwait(false);
            case "next":
                return await _mediaService.NextAsync().ConfigureAwait(false);
            case "previous":
            case "prev":
                return await _mediaService.PreviousAsync().ConfigureAwait(false);
            case "seek":
                return await _mediaService.SeekAsync(TimeSpan.FromSeconds(Math.Max(0, positionSeconds ?? 0))).ConfigureAwait(false);
            default:
                return false;
        }
    }

    object IWithNotchApi.State()
    {
        return _dispatcher.Invoke(BuildState);
    }

    private object BuildState()
    {
        return new
        {
            app = "WithNotch",
            version = Version,
            page = SelectedPage.ToString(),
            expanded = IsExpanded,
            media = new
            {
                title = Media.Title,
                artist = Media.Artist,
                album = Media.Album,
                source = Media.Source,
                playing = Media.IsPlaying,
                positionSeconds = (int)Math.Round(Media.PositionSeconds),
                durationSeconds = (int)Math.Round(_mediaService.Current.Duration.TotalSeconds)
            },
            system = new
            {
                cpuPercent = Math.Round(System.CpuPercent, 1),
                memoryPercent = Math.Round(System.MemoryPercent, 1),
                batteryPercent = System.HasBattery ? System.BatteryPercent : (int?)null,
                charging = System.IsCharging,
                networkDownBytesPerSecond = Math.Round(System.NetworkDown, 0),
                networkUpBytesPerSecond = Math.Round(System.NetworkUp, 0)
            },
            pomodoro = new
            {
                phase = Tools.Pomodoro.Engine.Phase.ToString(),
                status = Tools.Pomodoro.Engine.Status.ToString(),
                remainingSeconds = Tools.Pomodoro.Engine.RemainingSeconds,
                completedSessions = Tools.Pomodoro.Engine.CompletedFocusSessions
            },
            timers = Tools.Timers.Timers.Select(timer => new
            {
                label = timer.Timer.Label,
                remainingSeconds = timer.Timer.RemainingSeconds,
                running = timer.Timer.IsRunning
            }).ToArray(),
            notifications = Notifications.Items.Count,
            unread = UnreadCount,
            overlays = new
            {
                game = Overlays.GameEnabled,
                spotlight = Overlays.SpotlightEnabled
            }
        };
    }
}
