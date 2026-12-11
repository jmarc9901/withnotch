namespace WithNotch.Core.Models;

public enum NotificationLevel
{
    Info,
    Success,
    Warning,
    Error
}

/// <summary>Elemento del centro de actividad de WithNotch.</summary>
public sealed class NotificationItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Title { get; init; } = string.Empty;
    public string Body { get; init; } = string.Empty;
    public string Source { get; init; } = "WithNotch";
    public NotificationLevel Level { get; init; } = NotificationLevel.Info;
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.Now;

    public string TimeText => Timestamp.ToLocalTime().ToString("HH:mm");
}
