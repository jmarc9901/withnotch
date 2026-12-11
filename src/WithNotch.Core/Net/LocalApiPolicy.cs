using System.Security.Cryptography;
using System.Text;

namespace WithNotch.Core.Net;

/// <summary>
/// Reglas de acceso de la API HTTP local. La API solo debe atender a procesos del
/// propio equipo: nada de navegadores (que podrían leer el estado desde una web
/// cualquiera) ni de dominios que resuelvan a 127.0.0.1 (DNS rebinding).
/// </summary>
public static class LocalApiPolicy
{
    public const int MaxTitleLength = 200;
    public const int MaxBodyLength = 4000;
    public const int MaxSourceLength = 60;
    public const int MaxLabelLength = 100;

    /// <summary>
    /// Una petición de navegador siempre lleva <c>Origin</c> o <c>Sec-Fetch-Site</c>.
    /// Los clientes locales (curl, PowerShell, apps de escritorio) no.
    /// </summary>
    public static bool IsBrowserRequest(string? origin, string? secFetchSite)
        => !string.IsNullOrWhiteSpace(origin) || !string.IsNullOrWhiteSpace(secFetchSite);

    /// <summary>
    /// Acepta solo nombres de host de loopback. Un ataque de DNS rebinding llega con
    /// el Host del dominio atacante, así que basta con rechazar cualquier otro valor.
    /// Si no hay Host (clientes HTTP/1.0 muy simples) se permite: el socket ya está
    /// enlazado a 127.0.0.1.
    /// </summary>
    public static bool IsAllowedHost(string? host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return true;
        }

        var value = host.Trim();

        if (value.StartsWith('['))
        {
            var close = value.IndexOf(']');
            if (close < 0)
            {
                return false;
            }

            value = value[1..close];
        }
        else
        {
            var colon = value.LastIndexOf(':');
            if (colon >= 0 && value.IndexOf(':') == colon)
            {
                value = value[..colon];
            }
        }

        return value.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
            || value.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || value.Equals("::1", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Compara el token configurado con el recibido sin filtrar información por el
    /// tiempo de respuesta. Sin token configurado, la comprobación siempre pasa.
    /// </summary>
    public static bool TokenMatches(string? expected, string? provided)
    {
        if (string.IsNullOrEmpty(expected))
        {
            return true;
        }

        if (string.IsNullOrEmpty(provided))
        {
            return false;
        }

        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var providedBytes = Encoding.UTF8.GetBytes(provided);
        return CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
    }

    /// <summary>Recorta y limpia un texto recibido por la API para acotar memoria y registro.</summary>
    public static string Clamp(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var text = value.Trim();
        return text.Length <= maxLength ? text : text[..maxLength];
    }
}
