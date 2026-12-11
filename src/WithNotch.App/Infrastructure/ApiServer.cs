using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using WithNotch.Core.Models;
using WithNotch.Core.Net;

namespace WithNotch.Infrastructure;

/// <summary>
/// API HTTP mínima sobre 127.0.0.1 (sin HttpListener ni permisos de administrador).
/// Permite que scripts y herramientas envíen notificaciones, temporizadores y controlen el reproductor.
/// </summary>
public sealed class ApiServer : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private readonly IWithNotchApi _api;
    private readonly SettingsStore _settings;
    private readonly NotificationService _notifications;
    private readonly object _gate = new();
    private CancellationTokenSource? _cts;
    private TcpListener? _listener;
    private int _port;
    private bool _running;

    public ApiServer(IWithNotchApi api, SettingsStore settings, NotificationService notifications)
    {
        _api = api;
        _settings = settings;
        _notifications = notifications;
    }

    public bool IsRunning
    {
        get
        {
            lock (_gate)
            {
                return _running;
            }
        }
    }

    public int Port
    {
        get
        {
            lock (_gate)
            {
                return _port;
            }
        }
    }

    public bool Start(int port)
    {
        lock (_gate)
        {
            if (_running)
            {
                return true;
            }

            try
            {
                _cts = new CancellationTokenSource();
                _listener = new TcpListener(IPAddress.Loopback, port);
                _listener.Start();
                _port = port;
                _running = true;
                _ = Task.Run(() => AcceptLoopAsync(_listener, _cts.Token));
                Logger.Info($"API local escuchando en http://127.0.0.1:{port}/");
                return true;
            }
            catch (SocketException ex)
            {
                _running = false;
                _listener = null;
                Logger.Warn($"No se pudo iniciar la API en el puerto {port}: {ex.Message}");
                _notifications.Show(
                    "API local no disponible",
                    $"El puerto {port} está ocupado. Cámbialo en Ajustes.",
                    "WithNotch",
                    NotificationLevel.Warning);
                return false;
            }
        }
    }

    public void Stop()
    {
        lock (_gate)
        {
            if (!_running)
            {
                return;
            }

            _running = false;
            try
            {
                _cts?.Cancel();
                _listener?.Stop();
            }
            catch
            {
                // Ignorar.
            }
            finally
            {
                _listener = null;
                _cts?.Dispose();
                _cts = null;
            }
        }
    }

    public void Restart(int port)
    {
        // Stop() cierra el socket de escucha de forma síncrona, así que el puerto se
        // puede volver a enlazar de inmediato sin bloquear el hilo de la interfaz.
        Stop();
        Start(port);
    }

    private async Task AcceptLoopAsync(TcpListener listener, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                var client = await listener.AcceptTcpClientAsync(token).ConfigureAwait(false);
                _ = Task.Run(() => HandleClientAsync(client, token), token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (SocketException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (Exception ex)
            {
                Logger.Warn($"Error aceptando conexión API: {ex.Message}");
            }
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken token)
    {
        using (client)
        {
            client.ReceiveTimeout = 5000;
            client.SendTimeout = 5000;

            try
            {
                await using var stream = client.GetStream();
                var request = await HttpRequestReader.ReadAsync(stream, token).ConfigureAwait(false);
                if (request is null)
                {
                    await WriteResponseAsync(stream, 400, new { error = "Solicitud inválida" }, token).ConfigureAwait(false);
                    return;
                }

                // Solo procesos locales: ni navegadores (Origin / Sec-Fetch-Site) ni DNS rebinding (Host).
                if (!LocalApiPolicy.IsAllowedHost(request.Header("host")))
                {
                    await WriteResponseAsync(stream, 403, new { error = "Host no permitido" }, token).ConfigureAwait(false);
                    return;
                }

                if (LocalApiPolicy.IsBrowserRequest(request.Header("origin"), request.Header("sec-fetch-site")))
                {
                    await WriteResponseAsync(stream, 403, new { error = "Las páginas web no pueden usar la API local" }, token).ConfigureAwait(false);
                    return;
                }

                if (request.Method == "OPTIONS")
                {
                    await WriteResponseAsync(stream, 204, null, token).ConfigureAwait(false);
                    return;
                }

                if (!LocalApiPolicy.TokenMatches(_settings.Settings.ApiToken, request.Header("x-withnotch-token")))
                {
                    await WriteResponseAsync(stream, 401, new { error = "Token requerido o incorrecto" }, token).ConfigureAwait(false);
                    return;
                }

                var (status, payload) = await DispatchAsync(request).ConfigureAwait(false);
                await WriteResponseAsync(stream, status, payload, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Cerrando.
            }
            catch (Exception ex)
            {
                Logger.Warn($"Error atendiendo API: {ex.Message}");
                try
                {
                    await using var stream = client.GetStream();
                    await WriteResponseAsync(stream, 500, new { error = "Error interno" }, token).ConfigureAwait(false);
                }
                catch
                {
                    // Ignorar.
                }
            }
        }
    }

    private async Task<(int Status, object? Payload)> DispatchAsync(HttpRequest request)
    {
        var path = request.Path.TrimEnd('/');
        if (path.Length == 0)
        {
            path = "/";
        }

        switch (request.Method, path)
        {
            case ("GET", "/health"):
                return (200, new { ok = true, app = "WithNotch", version = _api.Version, port = Port });

            case ("GET", "/state"):
                return (200, _api.State());

            case ("POST", "/notify"):
            {
                var (title, body, source, level) = ParseNotification(request);
                if (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(body))
                {
                    return (400, new { error = "Se requiere title o body" });
                }

                _api.Notify(title, body, source, level);
                return (200, new { ok = true });
            }

            case ("POST", "/timer"):
            {
                var label = "Temporizador";
                var seconds = 0;
                if (TryParseJson(request.Body, out var doc))
                {
                    using (doc)
                    {
                        var root = doc.RootElement;
                        if (root.TryGetProperty("label", out var labelElement) && labelElement.ValueKind == JsonValueKind.String)
                        {
                            label = LocalApiPolicy.Clamp(labelElement.GetString(), LocalApiPolicy.MaxLabelLength);
                            if (label.Length == 0)
                            {
                                label = "Temporizador";
                            }
                        }

                        if (root.TryGetProperty("seconds", out var secondsElement) && secondsElement.TryGetInt32(out var directSeconds))
                        {
                            seconds = directSeconds;
                        }
                        else if (root.TryGetProperty("minutes", out var minutesElement) &&
                                 minutesElement.TryGetDouble(out var minutes))
                        {
                            seconds = (int)Math.Round(minutes * 60);
                        }
                    }
                }

                if (seconds <= 0)
                {
                    return (400, new { error = "Indica seconds o minutes" });
                }

                var ok = _api.AddTimer(label, Math.Clamp(seconds, 1, 86400));
                return (ok ? 200 : 400, new { ok });
            }

            case ("POST", "/pomodoro"):
            {
                var action = ParseString(request.Body, "action") ?? "toggle";
                var ok = _api.Pomodoro(action);
                return (ok ? 200 : 400, new { ok, action });
            }

            case ("POST", "/media"):
            {
                var action = ParseString(request.Body, "action") ?? "toggle";
                int? position = null;
                if (TryParseJson(request.Body, out var doc))
                {
                    using (doc)
                    {
                        if (doc.RootElement.TryGetProperty("seconds", out var secondsElement) &&
                            secondsElement.TryGetInt32(out var seconds))
                        {
                            position = seconds;
                        }
                    }
                }

                var ok = await _api.MediaAsync(action, position).ConfigureAwait(false);
                return (ok ? 200 : 400, new { ok, action });
            }

            default:
                return (404, new { error = "Ruta no encontrada", endpoints = new[] { "/health", "/state", "/notify", "/timer", "/pomodoro", "/media" } });
        }
    }

    private static (string Title, string Body, string Source, NotificationLevel Level) ParseNotification(HttpRequest request)
    {
        if (TryParseJson(request.Body, out var doc))
        {
            using (doc)
            {
                var root = doc.RootElement;
                var title = LocalApiPolicy.Clamp(GetString(root, "title"), LocalApiPolicy.MaxTitleLength);
                var body = LocalApiPolicy.Clamp(GetString(root, "body") ?? GetString(root, "message"), LocalApiPolicy.MaxBodyLength);
                var source = LocalApiPolicy.Clamp(GetString(root, "source"), LocalApiPolicy.MaxSourceLength);
                var levelText = GetString(root, "level") ?? "info";
                if (title.Length == 0)
                {
                    title = "WithNotch";
                }

                if (source.Length == 0)
                {
                    source = "API";
                }

                var level = Enum.TryParse<NotificationLevel>(levelText, ignoreCase: true, out var parsed)
                    ? parsed
                    : NotificationLevel.Info;
                return (title, body, source, level);
            }
        }

        var plain = LocalApiPolicy.Clamp(request.Body, LocalApiPolicy.MaxBodyLength);
        return (plain.Length <= 80 ? "WithNotch" : "Mensaje", plain, "API", NotificationLevel.Info);
    }

    private static string? ParseString(string body, string property)
    {
        if (!TryParseJson(body, out var doc))
        {
            return null;
        }

        using (doc)
        {
            return GetString(doc.RootElement, property);
        }
    }

    private static string? GetString(JsonElement element, string property)
        => element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static bool TryParseJson(string body, out JsonDocument doc)
    {
        doc = null!;
        if (string.IsNullOrWhiteSpace(body) || !body.TrimStart().StartsWith('{'))
        {
            return false;
        }

        try
        {
            doc = JsonDocument.Parse(body);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static async Task WriteResponseAsync(NetworkStream stream, int status, object? payload, CancellationToken token)
    {
        var reason = status switch
        {
            200 => "OK",
            204 => "No Content",
            400 => "Bad Request",
            401 => "Unauthorized",
            403 => "Forbidden",
            404 => "Not Found",
            405 => "Method Not Allowed",
            _ => "Internal Server Error"
        };

        var body = payload is null ? string.Empty : JsonSerializer.Serialize(payload, JsonOptions);
        var bodyBytes = Encoding.UTF8.GetBytes(body);
        var header = new StringBuilder()
            .Append("HTTP/1.1 ").Append(status).Append(' ').Append(reason).Append("\r\n")
            .Append("Content-Type: application/json; charset=utf-8\r\n")
            .Append("Content-Length: ").Append(bodyBytes.Length).Append("\r\n")
            .Append("Cache-Control: no-store\r\n")
            .Append("X-Content-Type-Options: nosniff\r\n")
            .Append("Connection: close\r\n\r\n")
            .ToString();

        await stream.WriteAsync(Encoding.ASCII.GetBytes(header), token).ConfigureAwait(false);
        if (bodyBytes.Length > 0)
        {
            await stream.WriteAsync(bodyBytes, token).ConfigureAwait(false);
        }

        await stream.FlushAsync(token).ConfigureAwait(false);
    }

    public void Dispose()
    {
        Stop();
        lock (_gate)
        {
            _cts?.Dispose();
            _cts = null;
        }
    }

}
