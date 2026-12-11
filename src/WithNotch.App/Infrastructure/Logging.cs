using System.Diagnostics;

namespace WithNotch.Infrastructure;

public static class AppPaths
{
    public static string Root { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WithNotch");

    public static string Logs { get; } = Path.Combine(Root, "logs");
    public static string ClipboardPins { get; } = Path.Combine(Root, "clipboard");
    public static string SettingsFile { get; } = Path.Combine(Root, "settings.json");
    public static string NotesFile { get; } = Path.Combine(Root, "notes.json");
    public static string ClipboardFile { get; } = Path.Combine(Root, "clipboard.json");

    public static string Downloads
    {
        get
        {
            try
            {
                var path = NativeMethods.GetDownloadsFolder();
                return Directory.Exists(path)
                    ? path
                    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            }
            catch (Exception ex)
            {
                Logger.Warn($"No se pudo resolver la carpeta de descargas: {ex.Message}");
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            }
        }
    }

    public static void EnsureCreated()
    {
        MigrateFromLegacyName();
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(Logs);
    }

    /// <summary>Al renombrar el producto, los datos de la versión anterior se mueven una sola vez.</summary>
    private static void MigrateFromLegacyName()
    {
        try
        {
            var legacy = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Notch");

            if (Directory.Exists(Root) || !Directory.Exists(legacy))
            {
                return;
            }

            Directory.Move(legacy, Root);
            Logger.Info("Datos de la versión anterior migrados a %AppData%\\WithNotch.");
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudieron migrar los datos anteriores: {ex.Message}");
        }
    }
}

public static class Logger
{
    private const long MaxLogBytes = 2 * 1024 * 1024;
    private const int MaxMessageLength = 4000;
    private static readonly object Gate = new();
    private static string LogFile => Path.Combine(AppPaths.Logs, "withnotch.log");

    public static void Info(string message) => Write("INFO", message);
    public static void Warn(string message) => Write("WARN", message);

    public static void Error(string message, Exception? exception = null)
        => Write("ERROR", exception is null ? message : $"{message} :: {exception}");

    private static void Write(string level, string message)
    {
        // Parte de los textos vienen de la API, que es entrada externa: nada de saltos
        // de línea (permitirían falsificar entradas) ni mensajes sin límite.
        var safe = Sanitize(message);
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(AppPaths.Logs);
                RotateIfNeeded();
                File.AppendAllText(LogFile, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {safe}{Environment.NewLine}");
                Debug.WriteLine($"[WithNotch:{level}] {message}");
            }
        }
        catch
        {
            // El registro nunca debe tumbar la aplicación.
        }
    }

    private static string Sanitize(string? message)
    {
        if (string.IsNullOrEmpty(message))
        {
            return string.Empty;
        }

        var text = message.Replace('\r', ' ').Replace('\n', ' ');
        return text.Length <= MaxMessageLength ? text : text[..MaxMessageLength] + "…";
    }

    private static void RotateIfNeeded()
    {
        var info = new FileInfo(LogFile);
        if (!info.Exists || info.Length < MaxLogBytes)
        {
            return;
        }

        var previous = LogFile + ".1";
        var older = LogFile + ".2";
        try
        {
            if (File.Exists(older))
            {
                File.Delete(older);
            }

            if (File.Exists(previous))
            {
                File.Move(previous, older);
            }

            File.Move(LogFile, previous);
        }
        catch
        {
            // Ignorar fallos de rotación.
        }
    }
}
