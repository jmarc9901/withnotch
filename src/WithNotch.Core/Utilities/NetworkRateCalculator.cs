namespace WithNotch.Core.Utilities;

public readonly record struct NetworkSample(ulong Received, ulong Sent, DateTimeOffset Timestamp);

/// <summary>Velocidad de red instantánea a partir de contadores acumulados.</summary>
public static class NetworkRateCalculator
{
    public static (double DownBytesPerSecond, double UpBytesPerSecond) Calculate(NetworkSample previous, NetworkSample current)
    {
        var seconds = (current.Timestamp - previous.Timestamp).TotalSeconds;
        if (seconds <= 0.05)
        {
            return (0, 0);
        }

        var down = current.Received >= previous.Received
            ? (current.Received - previous.Received) / seconds
            : 0;
        var up = current.Sent >= previous.Sent
            ? (current.Sent - previous.Sent) / seconds
            : 0;

        return (Math.Max(0, down), Math.Max(0, up));
    }
}
