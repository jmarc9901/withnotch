using System.Windows;
using System.Windows.Interop;
using WithNotch.Core.Models;
using WithNotch.Infrastructure;
using WithNotch.ViewModels;
using WithNotch.Views;

namespace WithNotch;

/// <summary>Compone todos los servicios, vistas y ventanas de WithNotch y controla su ciclo de vida.</summary>
public sealed class AppHost : IDisposable
{
    private readonly SettingsStore _settings;
    private readonly ThemeService _theme;
    private readonly NotificationService _notifications;
    private readonly StartupService _startup;
    private readonly MediaService _media;
    private readonly AudioService _audio;
    private readonly ClipboardService _clipboard;
    private readonly DownloadMonitorService _downloads;
    private readonly SystemMonitorService _systemMonitor;
    private readonly NoteStore _noteStore;
    private readonly NoteWindowManager _noteWindows;
    private readonly ToolsViewModel _tools;
    private readonly OverlaysViewModel _overlays;
    private readonly ApiServer _api;
    private readonly HotkeyService _hotkeys;
    private readonly FullscreenWatcher _fullscreen;
    private readonly TrayService _tray;
    private readonly EventWaitHandle _showEvent;
    private readonly Thread _showThread;
    private HwndSource? _messageSource;
    private bool _disposed;
    private bool _started;

    public AppHost()
    {
        AppPaths.EnsureCreated();

        _settings = new SettingsStore();
        _settings.Load();

        _theme = new ThemeService();
        _theme.Apply(_settings.Settings);

        _notifications = new NotificationService();
        _startup = new StartupService();
        _media = new MediaService();
        _audio = new AudioService();
        _clipboard = new ClipboardService(_settings.Settings);
        _downloads = new DownloadMonitorService();
        _downloads.Start();
        _systemMonitor = new SystemMonitorService();

        _noteStore = new NoteStore();
        _noteStore.Load(createWelcomeNote: _settings.Settings.IsFirstRun);
        if (_settings.Settings.IsFirstRun)
        {
            _settings.Settings.IsFirstRun = false;
            _settings.ScheduleSave();
        }

        _noteWindows = new NoteWindowManager(_noteStore);

        var media = new MediaViewModel(_media);
        var volume = new VolumeViewModel(_audio);
        var system = new SystemViewModel(_systemMonitor);
        _tools = new ToolsViewModel(_settings, _notifications, _downloads);
        var notes = new NotesViewModel(_noteStore, _noteWindows);
        var clipboard = new ClipboardViewModel(_clipboard, _settings, _notifications);
        var activity = new NotificationsViewModel(_notifications);
        _overlays = new OverlaysViewModel(_settings);
        var settings = new SettingsViewModel(_settings, _theme, _startup, _notifications, _clipboard, _tools.Pomodoro);

        ViewModel = new MainViewModel(
            media,
            volume,
            system,
            _tools,
            notes,
            clipboard,
            activity,
            _overlays,
            settings,
            _notifications,
            _media,
            _audio,
            _clipboard);

        _api = new ApiServer(ViewModel, _settings, _notifications);
        _hotkeys = new HotkeyService();
        _fullscreen = new FullscreenWatcher(_settings);

        var gameWindow = new GameOverlayWindow(ViewModel);
        var spotlightWindow = new SpotlightWindow(ViewModel);
        _overlays.Attach(gameWindow, spotlightWindow);

        Window = new MainWindow(ViewModel, _clipboard, _settings);
        Window.HwndReady += OnWindowHandleReady;

        settings.RestartApiRequested = port => _api.Restart(port);
        settings.StopApiRequested = _api.Stop;
        settings.RepositionRequested = () => Window.RepositionToMonitor();

        _fullscreen.HiddenChanged += OnFullscreenChanged;
        _notifications.Added += OnNotificationAdded;
        _systemMonitor.LowBattery += OnLowBattery;

        _tray = new TrayService(ViewModel, _settings, _startup, _notifications, Window.ShowIsland, Exit);

        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "WithNotch.ShowWindow", out _);
        _showThread = new Thread(ListenForSecondInstance)
        {
            IsBackground = true,
            Name = "WithNotch.SingleInstance"
        };
    }

    public MainViewModel ViewModel { get; }
    public MainWindow Window { get; }

    public void Start()
    {
        if (_started)
        {
            return;
        }

        _started = true;

        try
        {
            _audio.Initialize();
            _showThread.Start();
            Window.Show();
            ViewModel.IsExpanded = _settings.Settings.StartExpanded;

            if (_settings.Settings.ApiEnabled)
            {
                // ApiServer ya avisa por sí mismo si el puerto está ocupado.
                _api.Start(_settings.Settings.ApiPort);
            }

            _noteWindows.RestoreFloating();
            _ = _media.InitializeAsync();
            Logger.Info("WithNotch iniciado.");
        }
        catch (Exception ex)
        {
            Logger.Error("Error arrancando la interfaz.", ex);
            ViewModel.Notify("No se pudo iniciar por completo", ex.Message, "WithNotch", NotificationLevel.Error);
        }
    }

    private void OnWindowHandleReady(IntPtr hwnd)
    {
        try
        {
            _clipboard.Attach(hwnd);
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo activar el historial del portapapeles: {ex.Message}");
        }

        var failed = _hotkeys.RegisterAll(hwnd);
        _hotkeys.Pressed += OnHotkeyPressed;

        _messageSource = HwndSource.FromHwnd(hwnd);
        _messageSource?.AddHook(WindowMessageHook);

        if (failed.Count > 0)
        {
            _notifications.Show(
                "Algunos atajos están ocupados",
                string.Join(", ", failed.Select(binding => binding.Keys)),
                "Atajos",
                NotificationLevel.Warning);
        }
    }

    private IntPtr WindowMessageHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_CLIPBOARDUPDATE)
        {
            _clipboard.HandleClipboardUpdate();
        }

        if (_hotkeys.HandleMessage(msg, wParam))
        {
            handled = true;
        }

        return IntPtr.Zero;
    }

    private void OnHotkeyPressed(object? sender, HotkeyAction action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null)
        {
            return;
        }

        dispatcher.BeginInvoke(() =>
        {
            switch (action)
            {
                case HotkeyAction.ToggleIsland:
                    Window.ToggleIsland();
                    break;
                case HotkeyAction.NewNote:
                    Window.ShowIsland();
                    ViewModel.OpenNewNote();
                    break;
                case HotkeyAction.Timers:
                    Window.ShowIsland();
                    ViewModel.Navigate(PageKey.Tools);
                    break;
                case HotkeyAction.Pomodoro:
                    ViewModel.TogglePomodoroCommand.Execute(null);
                    break;
                case HotkeyAction.GameOverlay:
                    ViewModel.ToggleGameCommand.Execute(null);
                    break;
                case HotkeyAction.Spotlight:
                    ViewModel.ToggleSpotlightCommand.Execute(null);
                    break;
            }
        });
    }

    private void OnFullscreenChanged(object? sender, bool hidden)
    {
        var dispatcher = Application.Current?.Dispatcher;
        dispatcher?.BeginInvoke(() => Window.SetIslandVisible(!hidden));
    }

    private void OnNotificationAdded(object? sender, NotificationItem item)
    {
        Logger.Info($"Notificación [{item.Source}] {item.Title}: {item.Body}");
    }

    private void OnLowBattery(object? sender, int percent)
    {
        _notifications.Show(
            "Batería baja",
            $"Queda un {percent}% de batería. Conecta el cargador para no quedarte sin equipo.",
            "Sistema",
            NotificationLevel.Warning);
    }

    private void ListenForSecondInstance()
    {
        while (!_disposed)
        {
            try
            {
                if (!_showEvent.WaitOne(TimeSpan.FromSeconds(1)))
                {
                    continue;
                }
            }
            catch
            {
                return;
            }

            if (_disposed)
            {
                return;
            }

            var dispatcher = Application.Current?.Dispatcher;
            dispatcher?.BeginInvoke(Window.ShowIsland);
        }
    }

    public void NotifyError(Exception exception)
    {
        try
        {
            ViewModel.Notify(
                "Algo salió mal",
                string.IsNullOrWhiteSpace(exception.Message) ? exception.GetType().Name : exception.Message,
                "WithNotch",
                NotificationLevel.Error);
        }
        catch
        {
            // evitamos bucles de error
        }
    }

    public void Exit()
    {
        Window.AllowClose = true;
        Application.Current?.Shutdown();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Window.AllowClose = true;

        try
        {
            _showEvent.Set();
        }
        catch
        {
            // ignorado
        }

        try
        {
            _tray.Dispose();
        }
        catch (Exception ex)
        {
            Logger.Warn($"Error cerrando bandeja: {ex.Message}");
        }

        _notifications.Added -= OnNotificationAdded;
        _systemMonitor.LowBattery -= OnLowBattery;
        _fullscreen.HiddenChanged -= OnFullscreenChanged;
        _hotkeys.Pressed -= OnHotkeyPressed;
        _messageSource?.RemoveHook(WindowMessageHook);
        _messageSource = null;

        SafeDispose(_fullscreen, "pantalla completa");
        SafeDispose(_api, "API");
        SafeDispose(_hotkeys, "atajos");
        SafeDispose(ViewModel, "vista principal");
        SafeDispose(_noteWindows, "ventanas de notas");
        SafeDispose(_noteStore, "notas");
        SafeDispose(_systemMonitor, "monitor del sistema");
        SafeDispose(_downloads, "descargas");
        SafeDispose(_audio, "audio");
        SafeDispose(_media, "multimedia");
        SafeDispose(_clipboard, "portapapeles");
        SafeDispose(_settings, "ajustes");

        try
        {
            _showEvent.Dispose();
        }
        catch
        {
            // ignorado
        }
    }

    private static void SafeDispose(IDisposable disposable, string area)
    {
        try
        {
            disposable.Dispose();
        }
        catch (Exception ex)
        {
            Logger.Warn($"Error liberando {area}: {ex.Message}");
        }
    }
}
