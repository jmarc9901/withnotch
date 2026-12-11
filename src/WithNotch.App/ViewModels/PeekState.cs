using WithNotch.Core;

namespace WithNotch.ViewModels;

public enum PageKey
{
    Home,
    Media,
    System,
    Tools,
    Notes,
    Clipboard,
    Overlays,
    Activity,
    Settings
}

/// <summary>Contenido efímero que aparece dentro de la isla colapsada.</summary>
public sealed class PeekState : ObservableObject
{
    private string _icon = "\uE7E7";
    private string _title = string.Empty;
    private string _subtitle = string.Empty;
    private double? _value;

    public string Icon
    {
        get => _icon;
        set => SetProperty(ref _icon, value);
    }

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public string Subtitle
    {
        get => _subtitle;
        set => SetProperty(ref _subtitle, value);
    }

    public double? Value
    {
        get => _value;
        set
        {
            if (SetProperty(ref _value, value))
            {
                OnPropertyChanged(nameof(HasValue));
            }
        }
    }

    public bool HasValue => Value.HasValue;
}

public sealed record PeekRequest(string Icon, string Title, string Subtitle, double? Value = null);
