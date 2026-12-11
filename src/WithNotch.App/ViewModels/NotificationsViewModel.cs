using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using WithNotch.Core;
using WithNotch.Core.Models;
using WithNotch.Infrastructure;

namespace WithNotch.ViewModels;

public sealed class NotificationsViewModel : ObservableObject
{
    private readonly NotificationService _service;

    public NotificationsViewModel(NotificationService service)
    {
        _service = service;
        Items.CollectionChanged += OnItemsChanged;
        ClearCommand = new RelayCommand(Clear);
        RemoveCommand = new RelayCommand(parameter => Remove(parameter as NotificationItem));
        CopyCommand = new RelayCommand(parameter => Copy(parameter as NotificationItem));
    }

    public ObservableCollection<NotificationItem> Items => _service.Items;

    public RelayCommand ClearCommand { get; }
    public RelayCommand RemoveCommand { get; }
    public RelayCommand CopyCommand { get; }

    public bool HasItems => Items.Count > 0;

    public string CountText => Items.Count == 1 ? "1 actividad" : $"{Items.Count} actividades";

    public void MarkSeen()
    {
        OnPropertyChanged(nameof(HasItems), nameof(CountText));
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(HasItems), nameof(CountText));
    }

    private void Clear() => _service.Clear();

    private void Remove(NotificationItem? item)
    {
        if (item is not null)
        {
            _service.Remove(item);
        }
    }

    private void Copy(NotificationItem? item)
    {
        if (item is null)
        {
            return;
        }

        try
        {
            Clipboard.SetText($"{item.Title}\n{item.Body}");
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo copiar la notificación: {ex.Message}");
        }
    }
}
