using WithNotch.Core.Utilities;

namespace WithNotch.Core.Models;

public enum DownloadState
{
    Active,
    Completed,
    Failed
}

/// <summary>Descarga detectada en la carpeta Downloads del usuario.</summary>
public sealed class DownloadItem : ObservableObject
{
    private long _bytesReceived;
    private double _speedBytesPerSecond;
    private DownloadState _state = DownloadState.Active;

    public DownloadItem(string filePath, DateTimeOffset startedAt)
    {
        FilePath = filePath;
        StartedAt = startedAt;
    }

    public string FilePath { get; }
    public string FileName => Path.GetFileName(FilePath);
    public string DisplayName => DownloadHeuristics.CleanFileName(FileName);
    public DateTimeOffset StartedAt { get; }

    public long BytesReceived
    {
        get => _bytesReceived;
        private set
        {
            if (SetProperty(ref _bytesReceived, value))
            {
                OnPropertyChanged(nameof(SizeText));
            }
        }
    }

    public double SpeedBytesPerSecond
    {
        get => _speedBytesPerSecond;
        private set
        {
            if (SetProperty(ref _speedBytesPerSecond, value))
            {
                OnPropertyChanged(nameof(SpeedText));
            }
        }
    }

    public DownloadState State
    {
        get => _state;
        private set
        {
            if (SetProperty(ref _state, value))
            {
                OnPropertyChanged(nameof(IsActive), nameof(StateText));
            }
        }
    }

    public bool IsActive => State == DownloadState.Active;

    public string SizeText => Fmt.Bytes(BytesReceived);

    public string SpeedText => IsActive ? Fmt.Rate(SpeedBytesPerSecond) : string.Empty;

    public string StateText => State switch
    {
        DownloadState.Active => "Descargando",
        DownloadState.Completed => "Completada",
        _ => "Interrumpida"
    };

    public void ReportProgress(long bytesReceived, double speedBytesPerSecond)
    {
        BytesReceived = Math.Max(0, bytesReceived);
        SpeedBytesPerSecond = Math.Max(0, speedBytesPerSecond);
    }

    public void Complete()
    {
        SpeedBytesPerSecond = 0;
        State = DownloadState.Completed;
    }

    public void Fail()
    {
        SpeedBytesPerSecond = 0;
        State = DownloadState.Failed;
    }
}
