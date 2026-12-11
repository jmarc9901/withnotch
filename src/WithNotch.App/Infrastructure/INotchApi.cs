using WithNotch.Core.Models;

namespace WithNotch.Infrastructure;

/// <summary>Acciones que expone la API local de WithNotch.</summary>
public interface IWithNotchApi
{
    string Version { get; }

    void Notify(string title, string body, string source, NotificationLevel level);

    bool AddTimer(string label, int seconds);

    bool Pomodoro(string action);

    Task<bool> MediaAsync(string action, int? positionSeconds);

    object State();
}
