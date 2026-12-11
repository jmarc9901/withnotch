namespace WithNotch.Core.Utilities;

/// <summary>Detección de archivos temporales de descarga de navegadores.</summary>
public static class DownloadHeuristics
{
    public static readonly string[] PartialExtensions =
    {
        ".crdownload", ".part", ".partial", ".download", ".opdownload", ".!ut", ".tmp"
    };

    public static bool IsPartialFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        var extension = Path.GetExtension(path);
        return PartialExtensions.Any(ext => ext.Equals(extension, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Nombre limpio para mostrar (sin extensión temporal).</summary>
    public static string CleanFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return "Descarga";
        }

        foreach (var extension in PartialExtensions)
        {
            if (fileName.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
            {
                var cleaned = fileName[..^extension.Length];
                return cleaned.Length == 0 ? fileName : cleaned;
            }
        }

        return fileName;
    }

    public static string PartialKind(string path)
    {
        var extension = Path.GetExtension(path).ToLowerInvariant();
        return extension switch
        {
            ".crdownload" => "Chrome / Edge",
            ".part" => "Firefox",
            ".opdownload" => "Opera",
            ".!ut" => "uTorrent",
            _ => "Navegador"
        };
    }
}
