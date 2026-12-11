using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WithNotch.Core;
using WithNotch.Core.Models;
using WithNotch.Core.Utilities;
using WithNotch.Infrastructure;

namespace WithNotch.ViewModels;

/// <summary>Reproductor actual con interpolación suave de posición y carátula.</summary>
public sealed class MediaViewModel : ObservableObject, IDisposable
{
    private readonly MediaService _service;
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _timer;
    private DateTimeOffset _positionSyncedAt;
    private TimeSpan _positionBase;
    private byte[]? _artBytes;
    private bool _isSeeking;
    private bool _hasMedia;
    private bool _isPlaying;
    private bool _canNext;
    private bool _canPrevious;
    private bool _canSeek;
    private string _title = "Sin reproducción";
    private string _artist = "Abre Spotify, YouTube o tu reproductor";
    private string _album = string.Empty;
    private string _source = "SMTC";
    private BitmapImage? _art;
    private string _positionText = "00:00";
    private string _durationText = "00:00";
    private double _positionSeconds;
    private double _progressPercent;
    private double _durationSeconds;

    public MediaViewModel(MediaService service)
    {
        _service = service;
        _dispatcher = Dispatcher.CurrentDispatcher;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _timer.Tick += (_, _) => UpdatePosition();
        _timer.Start();

        _service.Changed += (_, info) => _dispatcher.BeginInvoke(() => Apply(info));
        _service.TrackChanged += (_, info) => _dispatcher.BeginInvoke(() => TrackChanged?.Invoke(this, info));

        PlayPauseCommand = new AsyncRelayCommand(
            () => _service.TogglePlaybackAsync(),
            () => _hasMedia);
        PlayPauseCommand.ExecutionFailed += ex => Logger.Error("Error control multimedia.", ex);

        NextCommand = new AsyncRelayCommand(
            () => _service.NextAsync(),
            () => _hasMedia && _canNext);
        NextCommand.ExecutionFailed += ex => Logger.Error("Error pasando de pista.", ex);

        PreviousCommand = new AsyncRelayCommand(
            () => _service.PreviousAsync(),
            () => _hasMedia && _canPrevious);
        PreviousCommand.ExecutionFailed += ex => Logger.Error("Error volviendo de pista.", ex);

        Apply(_service.Current, force: true);
    }

    public event EventHandler<MediaInfo>? TrackChanged;

    public string Title
    {
        get => _title;
        private set => SetProperty(ref _title, value);
    }

    public string Artist
    {
        get => _artist;
        private set => SetProperty(ref _artist, value);
    }

    public string Album
    {
        get => _album;
        private set
        {
            if (SetProperty(ref _album, value))
            {
                OnPropertyChanged(nameof(AlbumText));
                OnPropertyChanged(nameof(HasAlbum));
            }
        }
    }

    public string Source
    {
        get => _source;
        private set => SetProperty(ref _source, value);
    }

    public bool HasMedia
    {
        get => _hasMedia;
        private set
        {
            if (SetProperty(ref _hasMedia, value))
            {
                OnPropertyChanged(nameof(IsEmpty), nameof(PlayPauseCommand));
                PlayPauseCommand.RaiseCanExecuteChanged();
                NextCommand.RaiseCanExecuteChanged();
                PreviousCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsEmpty => !HasMedia;

    public bool IsPlaying
    {
        get => _isPlaying;
        private set
        {
            if (SetProperty(ref _isPlaying, value))
            {
                OnPropertyChanged(nameof(PlayGlyph));
            }
        }
    }

    public string PlayGlyph => IsPlaying ? "\uE769" : "\uE768";

    public bool CanNext
    {
        get => _canNext;
        private set
        {
            if (SetProperty(ref _canNext, value))
            {
                NextCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool CanPrevious
    {
        get => _canPrevious;
        private set
        {
            if (SetProperty(ref _canPrevious, value))
            {
                PreviousCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool CanSeek
    {
        get => _canSeek;
        private set => SetProperty(ref _canSeek, value);
    }

    public BitmapImage? Art
    {
        get => _art;
        private set
        {
            if (SetProperty(ref _art, value))
            {
                OnPropertyChanged(nameof(HasArt));
            }
        }
    }

    public bool HasArt => Art is not null;

    public bool HasAlbum => !string.IsNullOrWhiteSpace(Album);

    public string AlbumText => string.IsNullOrWhiteSpace(Album) ? Source : Album;

    public string PositionText
    {
        get => _positionText;
        private set => SetProperty(ref _positionText, value);
    }

    public string DurationText
    {
        get => _durationText;
        private set => SetProperty(ref _durationText, value);
    }

    public double PositionSeconds
    {
        get => _positionSeconds;
        private set => SetProperty(ref _positionSeconds, value);
    }

    public double DurationSeconds
    {
        get => _durationSeconds;
        private set => SetProperty(ref _durationSeconds, value);
    }

    public double ProgressPercent
    {
        get => _progressPercent;
        private set => SetProperty(ref _progressPercent, value);
    }

    public AsyncRelayCommand PlayPauseCommand { get; }
    public AsyncRelayCommand NextCommand { get; }
    public AsyncRelayCommand PreviousCommand { get; }

    public void BeginSeek() => _isSeeking = true;

    public async Task CommitSeekAsync(double seconds)
    {
        _isSeeking = false;
        var target = TimeSpan.FromSeconds(Math.Max(0, seconds));
        PositionSeconds = target.TotalSeconds;
        PositionText = Fmt.Clock(target);
        ProgressPercent = _service.Current.Duration > TimeSpan.Zero
            ? Math.Clamp(target.TotalSeconds / _service.Current.Duration.TotalSeconds * 100, 0, 100)
            : 0;
        await _service.SeekAsync(target).ConfigureAwait(true);
    }

    private void Apply(MediaInfo info, bool force = false)
    {
        var artworkChanged = force || !ReferenceEquals(info.Artwork, _artBytes);
        _artBytes = info.Artwork;

        HasMedia = info.HasMedia;
        IsPlaying = info.IsPlaying;
        CanNext = info.CanNext;
        CanPrevious = info.CanPrevious;
        CanSeek = info.CanSeek;
        Title = info.HasMedia ? info.Title : "Sin reproducción";
        Artist = info.HasMedia
            ? string.IsNullOrWhiteSpace(info.Artist) ? "Artista desconocido" : info.Artist
            : "Abre Spotify, YouTube o tu reproductor";
        Album = info.Album;
        Source = info.HasMedia ? info.SourceApp : "SMTC";
        DurationText = Fmt.Clock(info.Duration);
        DurationSeconds = info.Duration.TotalSeconds;
        _positionBase = info.Position;
        _positionSyncedAt = DateTimeOffset.Now;

        if (artworkChanged)
        {
            Art = DecodeArt(info.Artwork);
        }

        if (!_isSeeking || force)
        {
            PositionSeconds = info.Position.TotalSeconds;
            ProgressPercent = info.Duration > TimeSpan.Zero
                ? Math.Clamp(info.Position.TotalSeconds / info.Duration.TotalSeconds * 100, 0, 100)
                : 0;
        }

        PositionText = Fmt.Clock(info.Position);
        OnPropertyChanged(nameof(AlbumText));
        OnPropertyChanged(nameof(HasAlbum));
    }

    private void UpdatePosition()
    {
        if (!HasMedia)
        {
            return;
        }

        var info = _service.Current;
        var position = _positionBase;
        if (IsPlaying)
        {
            position += DateTimeOffset.Now - _positionSyncedAt;
        }

        if (info.Duration > TimeSpan.Zero && position > info.Duration)
        {
            position = info.Duration;
        }

        if (position < TimeSpan.Zero)
        {
            position = TimeSpan.Zero;
        }

        if (_isSeeking)
        {
            return;
        }

        PositionSeconds = position.TotalSeconds;
        PositionText = Fmt.Clock(position);
        ProgressPercent = info.Duration > TimeSpan.Zero
            ? Math.Clamp(position.TotalSeconds / info.Duration.TotalSeconds * 100, 0, 100)
            : 0;
    }

    private static BitmapImage? DecodeArt(byte[]? bytes)
    {
        if (bytes is null || bytes.Length == 0)
        {
            return null;
        }

        try
        {
            using var stream = new MemoryStream(bytes);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = 320;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Carátula no válida: {ex.Message}");
            return null;
        }
    }

    public void Dispose()
    {
        _timer.Stop();
    }
}
