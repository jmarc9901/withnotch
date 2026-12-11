using System.Collections.ObjectModel;
using System.Windows.Threading;
using WithNotch.Core;
using WithNotch.Core.Models;
using WithNotch.Infrastructure;

namespace WithNotch.ViewModels;

public sealed class AudioSessionViewModel : ObservableObject
{
    private readonly Action<int, double> _setVolume;
    private readonly Action<int> _toggleMute;
    private bool _updating;
    private double _volume;
    private bool _isMuted;

    public AudioSessionViewModel(AudioSessionInfo info, Action<int, double> setVolume, Action<int> toggleMute)
    {
        _setVolume = setVolume;
        _toggleMute = toggleMute;
        ProcessId = info.ProcessId;
        Name = info.DisplayName;
        Initial = info.Initial;
        _volume = info.Volume;
        _isMuted = info.IsMuted;
        ToggleMuteCommand = new RelayCommand(() => _toggleMute(ProcessId));
    }

    public int ProcessId { get; }
    public string Name { get; }
    public string Initial { get; }
    public RelayCommand ToggleMuteCommand { get; }

    public double Volume
    {
        get => _volume;
        set
        {
            if (!SetProperty(ref _volume, Math.Clamp(value, 0, 100)))
            {
                return;
            }

            OnPropertyChanged(nameof(VolumeText));
            if (!_updating)
            {
                _setVolume(ProcessId, _volume);
            }
        }
    }

    public bool IsMuted
    {
        get => _isMuted;
        private set
        {
            if (SetProperty(ref _isMuted, value))
            {
                OnPropertyChanged(nameof(VolumeText), nameof(MuteGlyph));
            }
        }
    }

    public string VolumeText => IsMuted ? "Silenciado" : $"{(int)Math.Round(Volume)}%";

    public string MuteGlyph => IsMuted ? "\uE74F" : "\uE767";

    public void Update(AudioSessionInfo info)
    {
        _updating = true;
        Volume = info.Volume;
        IsMuted = info.IsMuted;
        _updating = false;
    }
}

/// <summary>Mezclador maestro y por aplicación.</summary>
public sealed class VolumeViewModel : ObservableObject, IDisposable
{
    private readonly AudioService _audio;
    private readonly Dispatcher _dispatcher;
    private bool _updating;
    private double _masterVolume;
    private bool _isMuted;
    private string _deviceName = "Sin dispositivo de salida";
    private double _peakPercent;

    public VolumeViewModel(AudioService audio)
    {
        _audio = audio;
        _dispatcher = Dispatcher.CurrentDispatcher;
        _audio.Changed += (_, _) => _dispatcher.BeginInvoke(Apply);
        MuteCommand = new RelayCommand(_audio.ToggleMute);
        Refresh();
    }

    public ObservableCollection<AudioSessionViewModel> Sessions { get; } = new();

    public double MasterVolume
    {
        get => _masterVolume;
        set
        {
            var clamped = Math.Clamp(value, 0, 100);
            if (!SetProperty(ref _masterVolume, clamped))
            {
                return;
            }

            OnPropertyChanged(nameof(VolumeText));
            if (!_updating)
            {
                _audio.SetMasterVolume(clamped);
            }
        }
    }

    public string VolumeText => IsMuted ? "Silenciado" : $"{(int)Math.Round(MasterVolume)}%";

    public bool IsMuted
    {
        get => _isMuted;
        private set
        {
            if (SetProperty(ref _isMuted, value))
            {
                OnPropertyChanged(nameof(VolumeText), nameof(MuteGlyph));
            }
        }
    }

    public string MuteGlyph => IsMuted ? "\uE74F" : "\uE767";

    public string DeviceName
    {
        get => _deviceName;
        private set => SetProperty(ref _deviceName, value);
    }

    public double PeakPercent
    {
        get => _peakPercent;
        private set => SetProperty(ref _peakPercent, Math.Clamp(value, 0, 100));
    }

    public string SessionCountText => Sessions.Count == 0
        ? "Sin aplicaciones reproduciendo audio"
        : $"{Sessions.Count} aplicaciones con audio";

    public RelayCommand MuteCommand { get; }

    private void Refresh()
    {
        _updating = true;
        MasterVolume = _audio.MasterVolume;
        IsMuted = _audio.IsMuted;
        DeviceName = _audio.DeviceName;
        PeakPercent = _audio.Peak * 100;
        _updating = false;
        OnPropertyChanged(nameof(VolumeText), nameof(MuteGlyph));

        SyncSessions();
    }

    private void Apply()
    {
        _updating = true;
        MasterVolume = _audio.MasterVolume;
        IsMuted = _audio.IsMuted;
        DeviceName = _audio.DeviceName;
        PeakPercent = _audio.Peak * 100;
        _updating = false;
        OnPropertyChanged(nameof(VolumeText), nameof(MuteGlyph));
        SyncSessions();
    }

    private void SyncSessions()
    {
        var snapshot = _audio.Sessions;
        var seen = new HashSet<int>();

        foreach (var info in snapshot)
        {
            seen.Add(info.ProcessId);
            var existing = Sessions.FirstOrDefault(session => session.ProcessId == info.ProcessId);
            if (existing is null)
            {
                Sessions.Add(new AudioSessionViewModel(info, _audio.SetSessionVolume, _audio.ToggleSessionMute));
            }
            else
            {
                existing.Update(info);
            }
        }

        for (var i = Sessions.Count - 1; i >= 0; i--)
        {
            if (!seen.Contains(Sessions[i].ProcessId))
            {
                Sessions.RemoveAt(i);
            }
        }

        OnPropertyChanged(nameof(SessionCountText));
    }

    public void Dispose()
    {
    }
}
