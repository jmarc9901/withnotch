using System.Drawing;
using System.Windows;
using WithNotch.Core.Models;
using WithNotch.ViewModels;
using Forms = System.Windows.Forms;

namespace WithNotch.Infrastructure;

/// <summary>Icono de bandeja con menú rápido en español y globos opcionales.</summary>
public sealed class TrayService : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly MainViewModel _viewModel;
    private readonly SettingsStore _settings;
    private readonly StartupService _startup;
    private readonly NotificationService _notifications;
    private readonly Action _show;
    private readonly Action _exit;
    private readonly Forms.ToolStripMenuItem _startupItem;
    private bool _disposed;

    public TrayService(
        MainViewModel viewModel,
        SettingsStore settings,
        StartupService startup,
        NotificationService notifications,
        Action show,
        Action exit)
    {
        _viewModel = viewModel;
        _settings = settings;
        _startup = startup;
        _notifications = notifications;
        _show = show;
        _exit = exit;

        var menu = new Forms.ContextMenuStrip
        {
            ShowImageMargin = false,
            RenderMode = Forms.ToolStripRenderMode.System
        };

        menu.Items.Add(Item("Abrir WithNotch", () => Dispatch(() => _show())));
        menu.Items.Add(Item("Nueva nota", () => Dispatch(() => _viewModel.OpenNewNote())));
        menu.Items.Add(Item("Temporizadores", () => Dispatch(() => _viewModel.Navigate(PageKey.Tools))));
        menu.Items.Add(Item("Iniciar o pausar Pomodoro", () => Dispatch(() => _viewModel.TogglePomodoroCommand.Execute(null))));
        menu.Items.Add(Item("Overlay de juego", () => Dispatch(() => _viewModel.ToggleGameCommand.Execute(null))));
        menu.Items.Add(Item("Foco accesible", () => Dispatch(() => _viewModel.ToggleSpotlightCommand.Execute(null))));
        menu.Items.Add(new Forms.ToolStripSeparator());

        _startupItem = new Forms.ToolStripMenuItem("Iniciar con Windows")
        {
            CheckOnClick = true,
            Checked = _startup.IsEnabled()
        };
        _startupItem.Click += (_, _) =>
        {
            var wanted = _startupItem.Checked;
            if (!_startup.SetEnabled(wanted))
            {
                _startupItem.Checked = !wanted;
                Dispatch(() => _notifications.Show(
                    "No se pudo cambiar el arranque",
                    "Windows bloqueó el registro de inicio automático.",
                    "WithNotch",
                    NotificationLevel.Warning));
                return;
            }

            _settings.Settings.StartWithWindows = wanted;
            _settings.ScheduleSave();
        };
        menu.Items.Add(_startupItem);

        menu.Items.Add(Item("Ajustes", () => Dispatch(() => _viewModel.Navigate(PageKey.Settings))));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(Item("Salir de WithNotch", () => Dispatch(_exit)));

        _icon = new Forms.NotifyIcon
        {
            Text = "WithNotch · isla dinámica",
            Icon = LoadIcon(),
            Visible = true,
            ContextMenuStrip = menu
        };

        _icon.DoubleClick += (_, _) => Dispatch(() => _show());
        _icon.MouseClick += (_, args) =>
        {
            if (args.Button == Forms.MouseButtons.Left)
            {
                Dispatch(() => _show());
            }
        };

        _notifications.Added += OnNotificationAdded;
    }

    private void OnNotificationAdded(object? sender, NotificationItem item)
    {
        if (!_settings.Settings.SystemToasts || _disposed)
        {
            return;
        }

        try
        {
            Dispatch(() =>
            {
                _icon.BalloonTipTitle = item.Title;
                _icon.BalloonTipText = item.Body;
                _icon.BalloonTipIcon = item.Level switch
                {
                    NotificationLevel.Success => Forms.ToolTipIcon.Info,
                    NotificationLevel.Warning => Forms.ToolTipIcon.Warning,
                    NotificationLevel.Error => Forms.ToolTipIcon.Error,
                    _ => Forms.ToolTipIcon.None
                };
                _icon.ShowBalloonTip(3200);
            });
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo mostrar el globo de bandeja: {ex.Message}");
        }
    }

    private static Forms.ToolStripMenuItem Item(string text, Action action)
    {
        var item = new Forms.ToolStripMenuItem(text);
        item.Click += (_, _) => action();
        return item;
    }

    private static void Dispatch(Action action)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null)
        {
            return;
        }

        if (dispatcher.CheckAccess())
        {
            action();
        }
        else
        {
            dispatcher.BeginInvoke(action);
        }
    }

    private static Icon LoadIcon()
    {
        try
        {
            var resource = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Assets/withnotch.ico"));
            if (resource is not null)
            {
                using var stream = resource.Stream;
                using var icon = new Icon(stream, new System.Drawing.Size(32, 32));
                return (Icon)icon.Clone();
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo cargar el icono de bandeja: {ex.Message}");
        }

        return SystemIcons.Application;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _notifications.Added -= OnNotificationAdded;
        _icon.Visible = false;
        _icon.Dispose();
    }
}
