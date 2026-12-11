using System.Diagnostics;
using System.Runtime.InteropServices;
using WithNotch.Core.Models;
using WithNotch.Core.Utilities;

namespace WithNotch.Infrastructure;

/// <summary>Monitoriza CPU, RAM, red, batería y tiempo encendido con bajo coste.</summary>
public sealed class SystemMonitorService : IDisposable
{
    private readonly System.Threading.Timer _timer;
    private CpuTimes? _previousCpu;
    private NetworkSample? _previousNetwork;
    private List<System.Net.NetworkInformation.NetworkInterface> _adapters = new();
    private int _adapterAge = 100;
    private bool _lowBatteryNotified;
    private bool _loggedError;

    public SystemMonitorService()
    {
        _previousCpu = ReadCpu();
        _previousNetwork = ReadNetwork();
        _timer = new System.Threading.Timer(_ => Poll(), null, 1200, 1000);
    }

    public SystemSnapshot? Latest { get; private set; }

    public event EventHandler<SystemSnapshot>? SnapshotReady;

    public event EventHandler<int>? LowBattery;

    public IReadOnlyList<string> ActiveAdapterNames => _adapters
        .Where(a => a.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up)
        .Select(a => a.Name)
        .Where(name => !string.IsNullOrWhiteSpace(name))
        .Take(2)
        .ToList();

    private void Poll()
    {
        try
        {
            var now = DateTimeOffset.Now;
            var cpu = ReadCpu();
            var cpuPercent = _previousCpu is { } previousCpu
                ? CpuUsageCalculator.Calculate(previousCpu, cpu)
                : 0;
            _previousCpu = cpu;

            var memory = ReadMemory();
            var network = ReadNetwork();
            var (down, up) = _previousNetwork is { } previousNetwork
                ? NetworkRateCalculator.Calculate(previousNetwork, network)
                : (0, 0);
            _previousNetwork = network;

            var battery = ReadBattery();
            var snapshot = new SystemSnapshot(
                cpuPercent,
                memory.Used,
                memory.Total,
                down,
                up,
                battery.Percent,
                battery.IsCharging,
                battery.IsOnAc,
                battery.MinutesRemaining,
                TimeSpan.FromMilliseconds(Environment.TickCount64),
                now);

            Latest = snapshot;
            SnapshotReady?.Invoke(this, snapshot);

            if (battery.Percent is < 20 and >= 0 && !battery.IsOnAc)
            {
                if (!_lowBatteryNotified)
                {
                    _lowBatteryNotified = true;
                    LowBattery?.Invoke(this, battery.Percent.Value);
                }
            }
            else if (battery.IsOnAc || battery.Percent is > 25)
            {
                _lowBatteryNotified = false;
            }
        }
        catch (Exception ex)
        {
            if (!_loggedError)
            {
                _loggedError = true;
                Logger.Error("Error monitorizando el sistema.", ex);
            }
        }
    }

    private static CpuTimes ReadCpu()
    {
        NativeMethods.GetSystemTimes(out var idle, out var kernel, out var user);
        return new CpuTimes(idle.Value, kernel.Value, user.Value);
    }

    private static (long Used, long Total) ReadMemory()
    {
        var status = new NativeMethods.MEMORYSTATUSEX
        {
            dwLength = (uint)Marshal.SizeOf<NativeMethods.MEMORYSTATUSEX>()
        };

        if (!NativeMethods.GlobalMemoryStatusEx(ref status))
        {
            return (0, 0);
        }

        var total = (long)status.ullTotalPhys;
        var available = (long)status.ullAvailPhys;
        return (Math.Max(0, total - available), total);
    }

    private NetworkSample ReadNetwork()
    {
        ulong received = 0;
        ulong sent = 0;

        if (_adapterAge++ >= 10)
        {
            _adapterAge = 0;
            try
            {
                _adapters = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
                    .Where(a => a.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up
                                && a.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Loopback
                                && a.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Tunnel)
                    .ToList();
            }
            catch (Exception ex)
            {
                Logger.Warn($"No se pudieron enumerar adaptadores de red: {ex.Message}");
            }
        }

        foreach (var adapter in _adapters)
        {
            try
            {
                var stats = adapter.GetIPStatistics();
                received += (ulong)Math.Max(0, stats.BytesReceived);
                sent += (ulong)Math.Max(0, stats.BytesSent);
            }
            catch
            {
                // Adaptador desconectado entre lecturas.
            }
        }

        return new NetworkSample(received, sent, DateTimeOffset.Now);
    }

    private static (int? Percent, bool IsCharging, bool IsOnAc, int? MinutesRemaining) ReadBattery()
    {
        if (!NativeMethods.GetSystemPowerStatus(out var status) || status.BatteryFlag == 128)
        {
            return (null, false, true, null);
        }

        var percent = status.BatteryLifePercent == 255 ? (int?)null : status.BatteryLifePercent;
        var isOnAc = status.ACLineStatus == 1;
        var isCharging = (status.BatteryFlag & 8) != 0 && isOnAc;
        var minutes = status.BatteryLifeTime > 0 ? status.BatteryLifeTime / 60 : (int?)null;
        return (percent, isCharging, isOnAc, minutes);
    }

    public void Dispose() => _timer.Dispose();
}
