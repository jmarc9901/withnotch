using System.Globalization;

namespace WithNotch.Core.Utilities;

/// <summary>Formateadores de presentación compartidos por toda la interfaz.</summary>
public static class Fmt
{
    private static readonly string[] SizeUnits = { "B", "KB", "MB", "GB", "TB" };

    public static string Bytes(long bytes)
    {
        if (bytes < 0)
        {
            bytes = 0;
        }

        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < SizeUnits.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return unit == 0
            ? $"{bytes} B"
            : string.Format(CultureInfo.CurrentCulture, unit == 1 ? "{0:0.#} {1}" : "{0:0.#} {1}", value, SizeUnits[unit]);
    }

    public static string Rate(double bytesPerSecond) => $"{Bytes((long)Math.Max(0, bytesPerSecond))}/s";

    public static string Percent(double value) => $"{Math.Round(Math.Clamp(value, 0, 100), 0):0}%";

    public static string Clock(TimeSpan value)
    {
        if (value < TimeSpan.Zero)
        {
            value = TimeSpan.Zero;
        }

        return value.TotalHours >= 1
            ? $"{(int)value.TotalHours}:{value.Minutes:00}:{value.Seconds:00}"
            : $"{value.Minutes:00}:{value.Seconds:00}";
    }

    public static string Clock(int totalSeconds) => Clock(TimeSpan.FromSeconds(Math.Max(0, totalSeconds)));

    public static string ShortDuration(TimeSpan value)
    {
        if (value.TotalMinutes < 1)
        {
            return "< 1 min";
        }

        if (value.TotalHours < 1)
        {
            return $"{(int)Math.Round(value.TotalMinutes)} min";
        }

        if (value.TotalDays < 1)
        {
            return $"{(int)value.TotalHours} h {value.Minutes:00} min";
        }

        return $"{(int)value.TotalDays} d {(int)value.Hours} h";
    }

    public static string Uptime(TimeSpan value)
    {
        if (value.TotalDays >= 1)
        {
            return $"{(int)value.TotalDays} d {value.Hours} h";
        }

        return value.TotalHours >= 1
            ? $"{(int)value.TotalHours} h {value.Minutes} min"
            : $"{(int)value.TotalMinutes} min";
    }

    public static string RelativeTime(DateTimeOffset value)
    {
        var delta = DateTimeOffset.Now - value;
        if (delta.TotalSeconds < 45)
        {
            return "ahora";
        }

        if (delta.TotalMinutes < 60)
        {
            return $"hace {(int)delta.TotalMinutes} min";
        }

        if (delta.TotalHours < 24)
        {
            return $"hace {(int)delta.TotalHours} h";
        }

        if (delta.TotalDays < 7)
        {
            return $"hace {(int)delta.TotalDays} d";
        }

        return value.ToLocalTime().ToString("d MMM");
    }

    public static string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || maxLength <= 0)
        {
            return string.Empty;
        }

        return value.Length <= maxLength ? value : value[..(maxLength - 1)] + "…";
    }

    public static string OneLine(string value)
        => string.Join(' ', value
            .Split(new[] { '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Trim())
            .Where(part => part.Length > 0));

    public static string AppName(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "Aplicación";
        }

        var value = raw.Trim();

        if (value.Contains('!'))
        {
            value = value[..value.IndexOf('!')];
        }

        if (value.Contains('\\'))
        {
            value = Path.GetFileNameWithoutExtension(value);
        }

        if (value.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            value = value[..^4];
        }

        value = value.Replace('_', ' ').Trim();

        var known = value.ToLowerInvariant() switch
        {
            "chrome" => "Chrome",
            "msedge" => "Edge",
            "firefox" => "Firefox",
            "spotify" => "Spotify",
            "vlc" => "VLC",
            "discord" => "Discord",
            "steam" => "Steam",
            "explorer" => "Windows",
            "applicationframehost" => "Windows",
            "musicbee" => "MusicBee",
            "foobar2000" => "foobar2000",
            "tidal" => "TIDAL",
            "amazon music" => "Amazon Music",
            "youtube music" => "YouTube Music",
            "systemsettings" => "Configuración",
            "system sounds" => "Sonido del sistema",
            _ => string.Empty
        };

        if (!string.IsNullOrEmpty(known))
        {
            return known;
        }

        return value.Length == 0 ? "Aplicación" : char.ToUpperInvariant(value[0]) + value[1..];
    }
}
