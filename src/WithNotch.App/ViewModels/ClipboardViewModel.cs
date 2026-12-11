using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using WithNotch.Core;
using WithNotch.Infrastructure;

namespace WithNotch.ViewModels;

public sealed class ClipboardViewModel : ObservableObject
{
    private readonly ClipboardService _clipboard;
    private readonly SettingsStore _settings;
    private readonly NotificationService _notifications;

    public ClipboardViewModel(ClipboardService clipboard, SettingsStore settings, NotificationService notifications)
    {
        _clipboard = clipboard;
        _settings = settings;
        _notifications = notifications;

        ((INotifyCollectionChanged)Items).CollectionChanged += OnItemsChanged;
        CopyCommand = new RelayCommand(parameter => Copy(parameter as ClipboardEntry));
        PinCommand = new RelayCommand(parameter => Pin(parameter as ClipboardEntry));
        RemoveCommand = new RelayCommand(parameter => Remove(parameter as ClipboardEntry));
        ClearCommand = new RelayCommand(Clear, () => Items.Any(entry => !entry.IsPinned));
        ToggleCaptureCommand = new RelayCommand(ToggleCapture);
    }

    public ReadOnlyObservableCollection<ClipboardEntry> Items => _clipboard.Items;

    public RelayCommand CopyCommand { get; }
    public RelayCommand PinCommand { get; }
    public RelayCommand RemoveCommand { get; }
    public RelayCommand ClearCommand { get; }
    public RelayCommand ToggleCaptureCommand { get; }

    public bool IsCaptureEnabled => _clipboard.IsCaptureEnabled;

    public string CaptureText => IsCaptureEnabled ? "Captura activa" : "Captura en pausa";

    public string CaptureGlyph => IsCaptureEnabled ? "\uE769" : "\uE768";

    public string CountText => Items.Count == 0 ? "Historial vacío" : $"{Items.Count} elementos";

    public bool HasItems => Items.Count > 0;

    public bool HasPinned => Items.Any(entry => entry.IsPinned);

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(HasItems), nameof(CountText), nameof(HasPinned));
        ClearCommand.RaiseCanExecuteChanged();
    }

    private void Copy(ClipboardEntry? entry)
    {
        if (entry is null)
        {
            return;
        }

        if (!_clipboard.CopyToClipboard(entry))
        {
            _notifications.Show(
                "No se pudo copiar",
                "El portapapeles está ocupado. Inténtalo de nuevo.",
                "Portapapeles",
                Core.Models.NotificationLevel.Warning);
        }
    }

    private void Pin(ClipboardEntry? entry)
    {
        if (entry is null)
        {
            return;
        }

        _clipboard.TogglePin(entry);
        OnPropertyChanged(nameof(HasPinned));
        ClearCommand.RaiseCanExecuteChanged();
    }

    private void Remove(ClipboardEntry? entry)
    {
        if (entry is null)
        {
            return;
        }

        _clipboard.Remove(entry);
    }

    private void Clear()
    {
        _clipboard.ClearUnpinned();
        OnPropertyChanged(nameof(HasPinned));
        ClearCommand.RaiseCanExecuteChanged();
    }

    private void ToggleCapture()
    {
        _clipboard.SetCaptureEnabled(!_clipboard.IsCaptureEnabled);
        _settings.ScheduleSave();
        OnPropertyChanged(nameof(IsCaptureEnabled), nameof(CaptureText), nameof(CaptureGlyph));
    }
}
