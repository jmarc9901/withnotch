using WithNotch.Core.Models;
using WithNotch.Core.Utilities;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace WithNotch.Infrastructure;

/// <summary>Integración con el transporte multimedia global de Windows (SMTC).</summary>
public sealed class MediaService : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly System.Threading.Timer _pollTimer;
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private GlobalSystemMediaTransportControlsSession? _session;
    private byte[]? _artBytes;
    private string _artKey = string.Empty;
    private string _lastTrackKey = string.Empty;
    private bool _loggedError;

    public MediaService()
    {
        _pollTimer = new System.Threading.Timer(_ => _ = RefreshAsync(isPoll: true), null, Timeout.Infinite, Timeout.Infinite);
    }

    public MediaInfo Current { get; private set; } = MediaInfo.Empty;

    public bool IsAvailable => _manager is not null;

    /// <summary>Se dispara con cualquier actualización (posición incluida).</summary>
    public event EventHandler<MediaInfo>? Changed;

    /// <summary>Se dispara solo cuando cambia la pista o la aplicación de origen.</summary>
    public event EventHandler<MediaInfo>? TrackChanged;

    public async Task InitializeAsync()
    {
        try
        {
            _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            _manager.CurrentSessionChanged += (_, _) => _ = RefreshAsync(isPoll: false);
            _manager.SessionsChanged += (_, _) => _ = RefreshAsync(isPoll: false);
            await RefreshAsync(isPoll: false);
            _pollTimer.Change(2200, 2200);
            Logger.Info("SMTC inicializado.");
        }
        catch (Exception ex)
        {
            Logger.Warn($"SMTC no disponible: {ex.Message}");
        }
    }

    private async Task RefreshAsync(bool isPoll)
    {
        if (_manager is null || !await _gate.WaitAsync(0).ConfigureAwait(false))
        {
            return;
        }

        try
        {
            var session = _manager.GetCurrentSession();
            if (!ReferenceEquals(session, _session))
            {
                _session = session;
                _artBytes = null;
                _artKey = string.Empty;

                if (session is not null)
                {
                    session.MediaPropertiesChanged += (_, _) => _ = RefreshAsync(isPoll: false);
                    session.PlaybackInfoChanged += (_, _) => _ = RefreshAsync(isPoll: false);
                    session.TimelinePropertiesChanged += (_, _) => _ = RefreshAsync(isPoll: false);
                }
            }

            if (session is null)
            {
                Publish(MediaInfo.Empty);
                return;
            }

            var properties = await session.TryGetMediaPropertiesAsync();
            if (properties is null)
            {
                return;
            }

            var playback = session.GetPlaybackInfo();
            var timeline = session.GetTimelineProperties();

            var duration = timeline.EndTime > timeline.StartTime
                ? timeline.EndTime - timeline.StartTime
                : TimeSpan.Zero;
            var position = timeline.Position - timeline.StartTime;
            if (position < TimeSpan.Zero)
            {
                position = TimeSpan.Zero;
            }

            if (duration > TimeSpan.Zero && position > duration)
            {
                position = duration;
            }

            var trackKey = $"{properties.Title}|{properties.Artist}|{properties.AlbumTitle}|{session.SourceAppUserModelId}";
            var artwork = await TryGetArtworkAsync(properties, trackKey);

            var info = new MediaInfo(
                properties.Title ?? string.Empty,
                properties.Artist ?? string.Empty,
                properties.AlbumTitle ?? string.Empty,
                Fmt.AppName(session.SourceAppUserModelId),
                playback.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing,
                playback.Controls.IsNextEnabled,
                playback.Controls.IsPreviousEnabled,
                duration > TimeSpan.Zero,
                position,
                duration,
                artwork);

            Publish(info);
        }
        catch (Exception ex)
        {
            if (!_loggedError)
            {
                _loggedError = true;
                Logger.Warn($"Error leyendo SMTC (se silenciarán avisos repetidos): {ex.Message}");
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<byte[]?> TryGetArtworkAsync(
        GlobalSystemMediaTransportControlsSessionMediaProperties properties,
        string trackKey)
    {
        if (string.IsNullOrEmpty(trackKey) || trackKey == "|||")
        {
            return null;
        }

        if (_artKey == trackKey)
        {
            return _artBytes;
        }

        _artKey = trackKey;
        _artBytes = null;
        var thumbnail = properties.Thumbnail;
        if (thumbnail is null)
        {
            return null;
        }

        try
        {
            using var stream = await thumbnail.OpenReadAsync();
            var size = (uint)Math.Min(stream.Size, 4 * 1024 * 1024);
            if (size == 0)
            {
                return null;
            }

            using var reader = new DataReader(stream.GetInputStreamAt(0));
            await reader.LoadAsync(size);
            var bytes = new byte[size];
            reader.ReadBytes(bytes);
            _artBytes = bytes;
            return bytes;
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo leer la carátula: {ex.Message}");
            return null;
        }
    }

    private void Publish(MediaInfo info)
    {
        Current = info;
        Changed?.Invoke(this, info);

        var key = $"{info.Title}|{info.Artist}|{info.SourceApp}";
        if (key != _lastTrackKey)
        {
            _lastTrackKey = key;
            if (info.HasMedia)
            {
                TrackChanged?.Invoke(this, info);
            }
        }
    }

    public async Task<bool> TogglePlaybackAsync()
    {
        var session = _session;
        if (session is null)
        {
            return false;
        }

        try
        {
            if (Current.IsPlaying)
            {
                await session.TryPauseAsync();
            }
            else
            {
                await session.TryPlayAsync();
            }

            await Task.Delay(160);
            await RefreshAsync(isPoll: false);
            return true;
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo cambiar la reproducción: {ex.Message}");
            return false;
        }
    }

    public Task<bool> PlayAsync() => SetPlaybackAsync(play: true);

    public Task<bool> PauseAsync() => SetPlaybackAsync(play: false);

    private async Task<bool> SetPlaybackAsync(bool play)
    {
        var session = _session;
        if (session is null)
        {
            return false;
        }

        try
        {
            if (play)
            {
                await session.TryPlayAsync();
            }
            else
            {
                await session.TryPauseAsync();
            }

            await Task.Delay(140);
            await RefreshAsync(isPoll: false);
            return true;
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo {(play ? "reanudar" : "pausar")} la reproducción: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> NextAsync() => await TryControlAsync(async session => await session.TrySkipNextAsync());

    public async Task<bool> PreviousAsync() => await TryControlAsync(async session => await session.TrySkipPreviousAsync());

    private async Task<bool> TryControlAsync(Func<GlobalSystemMediaTransportControlsSession, Task<bool>> action)
    {
        var session = _session;
        if (session is null)
        {
            return false;
        }

        try
        {
            await action(session);
            await Task.Delay(160);
            await RefreshAsync(isPoll: false);
            return true;
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo controlar el reproductor: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> SeekAsync(TimeSpan position)
    {
        var session = _session;
        if (session is null)
        {
            return false;
        }

        try
        {
            var clamped = position < TimeSpan.Zero ? TimeSpan.Zero : position;
            await session.TryChangePlaybackPositionAsync(clamped.Ticks);
            await Task.Delay(120);
            await RefreshAsync(isPoll: false);
            return true;
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo mover la reproducción: {ex.Message}");
            return false;
        }
    }

    public void Dispose()
    {
        _pollTimer.Dispose();
        _gate.Dispose();
    }
}
