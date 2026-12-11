using System.Text.Json.Serialization;

namespace WithNotch.Core.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NoteColor
{
    Aurora,
    Ember,
    Mint,
    Gold,
    Slate
}

/// <summary>Nota rápida persistente. Puede vivir dentro de la isla o como ventana flotante.</summary>
public sealed class Note : ObservableObject
{
    private string _title = string.Empty;
    private string _content = string.Empty;
    private NoteColor _color = NoteColor.Aurora;
    private bool _isFloating;
    private double _x;
    private double _y;
    private DateTimeOffset _updatedAt = DateTimeOffset.Now;

    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.Now;

    public string Title
    {
        get => _title;
        set
        {
            if (SetProperty(ref _title, value ?? string.Empty))
            {
                Touch();
            }
        }
    }

    public string Content
    {
        get => _content;
        set
        {
            if (SetProperty(ref _content, value ?? string.Empty))
            {
                Touch();
            }
        }
    }

    public NoteColor Color
    {
        get => _color;
        set
        {
            if (SetProperty(ref _color, value))
            {
                Touch();
            }
        }
    }

    public bool IsFloating
    {
        get => _isFloating;
        set => SetProperty(ref _isFloating, value);
    }

    public double X
    {
        get => _x;
        set => SetProperty(ref _x, value);
    }

    public double Y
    {
        get => _y;
        set => SetProperty(ref _y, value);
    }

    public DateTimeOffset UpdatedAt
    {
        get => _updatedAt;
        set => SetProperty(ref _updatedAt, value);
    }

    [JsonIgnore]
    public string DisplayTitle => string.IsNullOrWhiteSpace(Title) ? "Nota sin título" : Title;

    [JsonIgnore]
    public string Preview
    {
        get
        {
            var text = Content.Replace("\r", " ").Replace("\n", " ").Trim();
            if (string.IsNullOrEmpty(text))
            {
                return "Escribe algo…";
            }

            return text.Length <= 70 ? text : text[..70] + "…";
        }
    }

    [JsonIgnore]
    public string UpdatedText
    {
        get
        {
            var delta = DateTimeOffset.Now - UpdatedAt;
            if (delta.TotalMinutes < 1)
            {
                return "ahora";
            }

            if (delta.TotalHours < 1)
            {
                return $"hace {(int)delta.TotalMinutes} min";
            }

            if (delta.TotalDays < 1)
            {
                return $"hace {(int)delta.TotalHours} h";
            }

            return UpdatedAt.ToLocalTime().ToString("d MMM");
        }
    }

    public void Touch()
    {
        UpdatedAt = DateTimeOffset.Now;
        OnPropertyChanged(nameof(DisplayTitle), nameof(Preview), nameof(UpdatedText));
    }
}
