namespace WithNotch.Core.Models;

/// <summary>Instantánea de métricas del equipo.</summary>
public sealed record SystemSnapshot(
    double CpuPercent,
    long MemoryUsedBytes,
    long MemoryTotalBytes,
    double NetworkDownBytesPerSecond,
    double NetworkUpBytesPerSecond,
    int? BatteryPercent,
    bool IsCharging,
    bool IsOnAcPower,
    int? BatteryMinutesRemaining,
    TimeSpan Uptime,
    DateTimeOffset Timestamp)
{
    public double MemoryPercent => MemoryTotalBytes > 0
        ? Math.Clamp(MemoryUsedBytes * 100.0 / MemoryTotalBytes, 0, 100)
        : 0;

    public bool HasBattery => BatteryPercent.HasValue;
}
