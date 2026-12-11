namespace WithNotch.Core.Utilities;

public readonly record struct CpuTimes(ulong Idle, ulong Kernel, ulong User);

/// <summary>Cálculo de uso de CPU a partir de deltas de GetSystemTimes.</summary>
public static class CpuUsageCalculator
{
    public static double Calculate(CpuTimes previous, CpuTimes current)
    {
        var idleDelta = current.Idle - previous.Idle;
        var totalDelta = (current.Kernel + current.User) - (previous.Kernel + previous.User);

        if (totalDelta == 0)
        {
            return 0;
        }

        var busyDelta = totalDelta > idleDelta ? totalDelta - idleDelta : 0;
        return Math.Clamp(busyDelta * 100.0 / totalDelta, 0, 100);
    }
}
