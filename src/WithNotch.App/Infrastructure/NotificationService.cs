using System.Collections.ObjectModel;
using System.Windows.Threading;
using WithNotch.Core.Models;

namespace WithNotch.Infrastructure;

/// <summary>Buzón único de actividad de la aplicación.</summary>
public sealed class NotificationService
{
    private readonly Dispatcher _dispatcher;

    public NotificationService()
    {
        _dispatcher = Dispatcher.CurrentDispatcher;
    }

    public ObservableCollection<NotificationItem> Items { get; } = new();

    public event EventHandler<NotificationItem>? Added;

    public void Show(string title, string body, string source = "WithNotch", NotificationLevel level = NotificationLevel.Info)
    {
        if (!_dispatcher.CheckAccess())
        {
            _dispatcher.BeginInvoke(() => Show(title, body, source, level));
            return;
        }

        var item = new NotificationItem
        {
            Title = string.IsNullOrWhiteSpace(title) ? "WithNotch" : title.Trim(),
            Body = string.IsNullOrWhiteSpace(body) ? string.Empty : body.Trim(),
            Source = string.IsNullOrWhiteSpace(source) ? "WithNotch" : source.Trim(),
            Level = level
        };

        Items.Insert(0, item);
        while (Items.Count > 60)
        {
            Items.RemoveAt(Items.Count - 1);
        }

        Logger.Info($"Notificación [{level}] {item.Title}: {item.Body}");
        Added?.Invoke(this, item);
    }

    public void Remove(NotificationItem item)
    {
        if (_dispatcher.CheckAccess())
        {
            Items.Remove(item);
        }
        else
        {
            _dispatcher.BeginInvoke(() => Items.Remove(item));
        }
    }

    public void Clear()
    {
        if (_dispatcher.CheckAccess())
        {
            Items.Clear();
        }
        else
        {
            _dispatcher.BeginInvoke(Items.Clear);
        }
    }
}
