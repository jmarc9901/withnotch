using WithNotch.Core.Utilities;

namespace WithNotch.Core.Tests;

public class CpuUsageCalculatorTests
{
    [Fact]
    public void Calculate_ReturnsBusyPercentage()
    {
        var previous = new CpuTimes(100, 200, 200);
        var current = new CpuTimes(150, 250, 250);

        Assert.Equal(50, CpuUsageCalculator.Calculate(previous, current), 3);
    }

    [Fact]
    public void Calculate_ReturnsZeroWhenThereIsNoDelta()
    {
        var times = new CpuTimes(10, 20, 30);
        Assert.Equal(0, CpuUsageCalculator.Calculate(times, times));
    }

    [Fact]
    public void Calculate_ClampsBetweenZeroAndHundred()
    {
        var previous = new CpuTimes(0, 0, 0);
        var allBusy = new CpuTimes(0, 100, 100);
        Assert.Equal(100, CpuUsageCalculator.Calculate(previous, allBusy), 3);

        var allIdle = new CpuTimes(200, 100, 100);
        Assert.Equal(0, CpuUsageCalculator.Calculate(previous, allIdle), 3);
    }
}

public class NetworkRateCalculatorTests
{
    private static readonly DateTimeOffset Origin = DateTimeOffset.UtcNow;

    [Fact]
    public void Calculate_UsesCounterDeltasOverTime()
    {
        var previous = new NetworkSample(1_000, 500, Origin);
        var current = new NetworkSample(3_000, 1_500, Origin.AddSeconds(2));

        var (down, up) = NetworkRateCalculator.Calculate(previous, current);
        Assert.Equal(1_000, down, 3);
        Assert.Equal(500, up, 3);
    }

    [Fact]
    public void Calculate_IgnoresSamplesThatAreTooClose()
    {
        var previous = new NetworkSample(1_000, 500, Origin);
        var current = new NetworkSample(9_000, 9_000, Origin.AddMilliseconds(20));

        Assert.Equal((0d, 0d), NetworkRateCalculator.Calculate(previous, current));
    }

    [Fact]
    public void Calculate_HandlesCounterResets()
    {
        var previous = new NetworkSample(5_000, 5_000, Origin);
        var current = new NetworkSample(100, 100, Origin.AddSeconds(1));

        Assert.Equal((0d, 0d), NetworkRateCalculator.Calculate(previous, current));
    }
}
