using System.Text.Json;
using System.Text.Json.Serialization;
using WithNotch.Core.Models;

namespace WithNotch.Infrastructure;

/// <summary>Carga y guarda ajustes con escritura atómica y debounce.</summary>
public sealed class SettingsStore : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly object _gate = new();
    private readonly Timer _saveTimer;
    private bool _pending;

    public SettingsStore()
    {
        _saveTimer = new Timer(_ => SaveNow(), null, Timeout.Infinite, Timeout.Infinite);
    }

    public AppSettings Settings { get; private set; } = new();

    public event EventHandler? Saved;

    public void Load()
    {
        AppPaths.EnsureCreated();
        var hadFile = File.Exists(AppPaths.SettingsFile);
        var previousSchema = 0;

        try
        {
            if (hadFile)
            {
                var json = File.ReadAllText(AppPaths.SettingsFile);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (loaded is not null)
                {
                    previousSchema = loaded.SchemaVersion;
                    Settings = loaded;
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Error("No se pudieron cargar los ajustes; se usarán los valores por defecto.", ex);
            Settings = new AppSettings();
            previousSchema = 0;
        }

        Settings.Normalize();

        // Migración de esquema 1 → 2: subir el vidrio por defecto para mejorar la legibilidad.
        if (previousSchema < AppSettings.CurrentSchemaVersion)
        {
            Settings.GlassOpacity = Math.Max(Settings.GlassOpacity, 0.96);
            Settings.Normalize();
            if (hadFile)
            {
                ScheduleSave();
            }
        }
    }

    public void ScheduleSave()
    {
        lock (_gate)
        {
            _pending = true;
        }

        _saveTimer.Change(650, Timeout.Infinite);
    }

    public void SaveNow()
    {
        lock (_gate)
        {
            if (!_pending)
            {
                return;
            }

            _pending = false;
            try
            {
                Settings.Normalize();
                var json = JsonSerializer.Serialize(Settings, JsonOptions);
                var temp = AppPaths.SettingsFile + ".tmp";
                File.WriteAllText(temp, json);
                File.Move(temp, AppPaths.SettingsFile, true);
                Saved?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                Logger.Error("No se pudieron guardar los ajustes.", ex);
            }
        }
    }

    public void Flush()
    {
        _saveTimer.Change(Timeout.Infinite, Timeout.Infinite);
        SaveNow();
    }

    public void Dispose()
    {
        Flush();
        _saveTimer.Dispose();
    }
}
