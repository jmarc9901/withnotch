namespace WithNotch.Core.Models;

public sealed record AudioDeviceInfo(string Id, string Name, bool IsDefault);

/// <summary>Sesión de audio de una aplicación en el dispositivo de salida activo.</summary>
public sealed record AudioSessionInfo(int ProcessId, string DisplayName, double Volume, bool IsMuted)
{
    public bool IsSystemSounds => ProcessId <= 0;

    public string Initial
    {
        get
        {
            var name = string.IsNullOrWhiteSpace(DisplayName) ? "Sistema" : DisplayName.Trim();
            return name.Length == 0 ? "?" : name[..1].ToUpperInvariant();
        }
    }

    public string VolumeText => IsMuted ? "Silenciado" : $"{(int)Math.Round(Volume)}%";
}
