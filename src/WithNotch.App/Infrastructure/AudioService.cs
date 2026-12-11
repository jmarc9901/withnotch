using System.Collections.Concurrent;
using System.Diagnostics;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using WithNotch.Core.Models;
using WithNotch.Core.Utilities;

namespace WithNotch.Infrastructure;

/// <summary>Volumen maestro, medidor de picos y mezclador por aplicación (WASAPI).</summary>
public sealed class AudioService : IDisposable
{
    private readonly BlockingCollection<Action> _commands = new();
    private readonly Thread _thread;
    private readonly Dictionary<int, double> _pendingSessionVolumes = new();
    private readonly object _pendingGate = new();
    private MMDeviceEnumerator? _enumerator;
    private MMDevice? _device;
    private AudioEndpointVolume? _volume;
    private AudioSessionManager? _sessionManager;
    private IReadOnlyList<AudioSessionInfo> _sessions = Array.Empty<AudioSessionInfo>();
    private int _retryCountdown;
    private bool _masterKnown;
    private volatile bool _initialized;
    private volatile bool _disposed;

    public AudioService()
    {
        _thread = new Thread(AudioLoop)
        {
            IsBackground = true,
            Name = "WithNotch.Audio"
        };
        _thread.SetApartmentState(ApartmentState.MTA);
        _thread.Start();
    }

    public bool IsAvailable { get; private set; }
    public string DeviceName { get; private set; } = "Sin dispositivo de salida";
    public double MasterVolume { get; private set; }
    public bool IsMuted { get; private set; }
    public double Peak { get; private set; }
    public IReadOnlyList<AudioSessionInfo> Sessions => _sessions;

    public event EventHandler? Changed;
    public event EventHandler<double>? MasterVolumeChanged;

    public void Initialize()
    {
        if (_disposed)
        {
            return;
        }

        _initialized = true;
        Queue(() => _retryCountdown = 0);
    }

    private void AudioLoop()
    {
        try
        {
            while (!_disposed)
            {
                if (_commands.TryTake(out var command, 750))
                {
                    try
                    {
                        command();
                    }
                    catch (Exception ex)
                    {
                        Logger.Warn($"Comando de audio falló: {ex.Message}");
                    }
                }

                if (_disposed)
                {
                    break;
                }

                if (_initialized)
                {
                    Poll();
                }
            }
        }
        finally
        {
            CleanupAudio();
        }
    }

    private void Queue(Action action)
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            _commands.Add(action);
        }
        catch (InvalidOperationException)
        {
            // La cola se cerró durante el cierre de la aplicación.
        }
    }

    private void InitializeCore()
    {
        try
        {
            _enumerator = new MMDeviceEnumerator();
            _device = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            _volume = _device.AudioEndpointVolume;
            _sessionManager = _device.AudioSessionManager;
            DeviceName = string.IsNullOrWhiteSpace(_device.FriendlyName) ? "Salida predeterminada" : _device.FriendlyName;
            IsAvailable = true;
            Logger.Info($"Audio inicializado: {DeviceName}");
        }
        catch (Exception ex)
        {
            IsAvailable = false;
            DeviceName = "Sin dispositivo de salida";
            Logger.Warn($"WASAPI no disponible: {ex.Message}");
        }
    }

    private void Poll()
    {
        bool changed;
        double? newMaster = null;

        if (_device is null)
        {
            if (_retryCountdown-- > 0)
            {
                return;
            }

            _retryCountdown = 6;
            CleanupAudio();
            InitializeCore();
            if (_device is null)
            {
                return;
            }
        }

        try
        {
            var volume = Math.Clamp(_volume?.MasterVolumeLevelScalar ?? 0, 0, 1) * 100;
            var muted = _volume?.Mute ?? false;
            var peak = Math.Clamp(_device.AudioMeterInformation?.MasterPeakValue ?? 0, 0, 1);

            if (_masterKnown && (Math.Abs(volume - MasterVolume) >= 0.5 || muted != IsMuted))
            {
                newMaster = volume;
            }

            _masterKnown = true;
            MasterVolume = volume;
            IsMuted = muted;
            Peak = peak;

            var sessions = ReadSessions();
            changed = !sessions.SequenceEqual(_sessions) || Math.Abs(peak - Peak) > 0.001;
            _sessions = sessions;
        }
        catch (Exception ex)
        {
            IsAvailable = false;
            Logger.Warn($"Fallo leyendo audio: {ex.Message}");
            CleanupAudio();
            return;
        }

        Changed?.Invoke(this, EventArgs.Empty);
        if (newMaster is { } value)
        {
            MasterVolumeChanged?.Invoke(this, value);
        }
    }

    private IReadOnlyList<AudioSessionInfo> ReadSessions()
    {
        if (_sessionManager is null)
        {
            return Array.Empty<AudioSessionInfo>();
        }

        var result = new List<AudioSessionInfo>();
        try
        {
            _sessionManager.RefreshSessions();
            var sessions = _sessionManager.Sessions;
            var pendingVolumes = DrainPendingSessionVolumes();
            for (var index = 0; index < sessions.Count; index++)
            {
                var session = sessions[index];
                try
                {
                    var pid = (int)session.GetProcessID;
                    var simple = session.SimpleAudioVolume;

                    if (pendingVolumes.TryGetValue(pid, out var pendingVolume))
                    {
                        simple.Volume = (float)Math.Clamp(pendingVolume / 100.0, 0, 1);
                        if (simple.Mute && pendingVolume > 0)
                        {
                            simple.Mute = false;
                        }
                    }

                    // La comprobación de estado va al final: si la sesión muere,
                    // ya no se toca el resto de sus punteros COM.
                    if (session.State != AudioSessionState.AudioSessionStateActive)
                    {
                        continue;
                    }

                    var name = ResolveName(pid, session.DisplayName);
                    result.Add(new AudioSessionInfo(
                        pid,
                        name,
                        Math.Round(Math.Clamp(simple.Volume, 0, 1) * 100),
                        simple.Mute));
                }
                catch
                {
                    // Sesiones que desaparecen mientras se enumeran.
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo enumerar sesiones de audio: {ex.Message}");
        }

        return result
            .GroupBy(session => session.ProcessId)
            .Select(group => group.First())
            .OrderBy(session => session.IsSystemSounds)
            .ThenBy(session => session.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private Dictionary<int, double> DrainPendingSessionVolumes()
    {
        lock (_pendingGate)
        {
            if (_pendingSessionVolumes.Count == 0)
            {
                return new Dictionary<int, double>();
            }

            var copy = new Dictionary<int, double>(_pendingSessionVolumes);
            _pendingSessionVolumes.Clear();
            return copy;
        }
    }

    private static string ResolveName(int pid, string? fallback)
    {
        if (pid <= 0)
        {
            return "Sonido del sistema";
        }

        try
        {
            using var process = Process.GetProcessById(pid);
            return Fmt.AppName(process.ProcessName);
        }
        catch
        {
            return Fmt.AppName(fallback);
        }
    }

    public void SetMasterVolume(double value)
    {
        var target = Math.Clamp(value, 0, 100);
        Queue(() =>
        {
            try
            {
                if (_volume is not null)
                {
                    _volume.MasterVolumeLevelScalar = (float)(target / 100.0);
                    if (_volume.Mute && target > 0)
                    {
                        _volume.Mute = false;
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Warn($"No se pudo ajustar el volumen: {ex.Message}");
            }
        });
    }

    public void ToggleMute()
    {
        Queue(() =>
        {
            try
            {
                if (_volume is not null)
                {
                    _volume.Mute = !_volume.Mute;
                }
            }
            catch (Exception ex)
            {
                Logger.Warn($"No se pudo silenciar: {ex.Message}");
            }
        });
    }

    public void SetSessionVolume(int processId, double volume)
    {
        lock (_pendingGate)
        {
            _pendingSessionVolumes[processId] = Math.Clamp(volume, 0, 100);
        }

        // Solo se aplica durante la siguiente enumeración, en el hilo de audio.
        Queue(() => { });
    }

    public void ToggleSessionMute(int processId)
    {
        Queue(() =>
        {
            try
            {
                if (_sessionManager is null)
                {
                    return;
                }

                _sessionManager.RefreshSessions();
                var sessions = _sessionManager.Sessions;
                for (var index = 0; index < sessions.Count; index++)
                {
                    var session = sessions[index];
                    try
                    {
                        if ((int)session.GetProcessID == processId)
                        {
                            session.SimpleAudioVolume.Mute = !session.SimpleAudioVolume.Mute;
                        }
                    }
                    catch
                    {
                        // Sesión terminada.
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Warn($"No se pudo silenciar la aplicación: {ex.Message}");
            }
        });
    }

    private void CleanupAudio()
    {
        try
        {
            _volume = null;
            _sessionManager = null;
            _device?.Dispose();
            _device = null;
            _enumerator?.Dispose();
            _enumerator = null;
            _masterKnown = false;
        }
        catch
        {
            // Ignorar.
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Queue(() => { });
        try
        {
            if (!_thread.Join(TimeSpan.FromSeconds(3)))
            {
                Logger.Warn("El hilo de audio no terminó a tiempo.");
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"Error cerrando audio: {ex.Message}");
        }

        _commands.Dispose();
    }
}
