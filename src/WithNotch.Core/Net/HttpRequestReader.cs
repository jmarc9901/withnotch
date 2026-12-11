using System.Text;

namespace WithNotch.Core.Net;

/// <summary>Petición HTTP/1.1 ya leída de un socket local.</summary>
public sealed record HttpRequest(string Method, string Path, IReadOnlyDictionary<string, string> Headers, string Body)
{
    /// <summary>Cabecera por nombre, sin distinguir mayúsculas. Devuelve null si no existe.</summary>
    public string? Header(string name) => Headers.TryGetValue(name, out var value) ? value : null;
}

/// <summary>
/// Lector mínimo de peticiones HTTP/1.1 sobre cualquier <see cref="Stream"/>.
/// No depende de la red, así que se puede probar con un MemoryStream.
/// </summary>
public static class HttpRequestReader
{
    public const int MaxHeaderBytes = 32 * 1024;
    public const int MaxBodyBytes = 64 * 1024;

    /// <summary>Lee una petición completa. Devuelve null si el flujo no contiene una petición válida.</summary>
    public static async Task<HttpRequest?> ReadAsync(Stream stream, CancellationToken token = default)
    {
        var buffer = new byte[MaxHeaderBytes];
        var length = 0;
        int headerEnd;

        while (true)
        {
            if (length == buffer.Length)
            {
                return null;
            }

            var read = await stream.ReadAsync(buffer.AsMemory(length, buffer.Length - length), token).ConfigureAwait(false);
            if (read <= 0)
            {
                return null;
            }

            length += read;
            headerEnd = IndexOfDoubleCrLf(buffer, length);
            if (headerEnd >= 0)
            {
                break;
            }
        }

        var headerText = Encoding.UTF8.GetString(buffer, 0, headerEnd);
        var lines = headerText.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length == 0)
        {
            return null;
        }

        var parts = lines[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2)
        {
            return null;
        }

        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 1; i < lines.Length; i++)
        {
            var separator = lines[i].IndexOf(':');
            if (separator > 0)
            {
                headers[lines[i][..separator].Trim()] = lines[i][(separator + 1)..].Trim();
            }
        }

        var contentLength = 0;
        if (headers.TryGetValue("content-length", out var lengthText))
        {
            int.TryParse(lengthText, out contentLength);
        }

        contentLength = Math.Clamp(contentLength, 0, MaxBodyBytes);

        var bodyStart = headerEnd + 4;
        var available = Math.Max(0, length - bodyStart);
        var body = new byte[Math.Max(contentLength, available)];
        if (available > 0)
        {
            Buffer.BlockCopy(buffer, bodyStart, body, 0, Math.Min(available, body.Length));
        }

        var offset = Math.Max(0, available);
        var missing = contentLength - available;
        while (missing > 0)
        {
            var read = await stream.ReadAsync(body.AsMemory(offset, missing), token).ConfigureAwait(false);
            if (read <= 0)
            {
                break;
            }

            offset += read;
            missing -= read;
        }

        var path = parts[1];
        var queryIndex = path.IndexOf('?');
        if (queryIndex >= 0)
        {
            path = path[..queryIndex];
        }

        return new HttpRequest(
            parts[0].ToUpperInvariant(),
            path,
            headers,
            Encoding.UTF8.GetString(body, 0, contentLength));
    }

    private static int IndexOfDoubleCrLf(byte[] bytes, int length)
    {
        for (var i = 0; i <= length - 4; i++)
        {
            if (bytes[i] == 13 && bytes[i + 1] == 10 && bytes[i + 2] == 13 && bytes[i + 3] == 10)
            {
                return i;
            }
        }

        return -1;
    }
}
