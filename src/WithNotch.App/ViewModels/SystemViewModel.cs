using System.Diagnostics;
using System.Globalization;
using System.Windows.Media;
using System.Windows.Threading;
using WithNotch.Core;
using WithNotch.Core.Models;
using WithNotch.Core.Utilities;
using WithNotch.Infrastructure;
using WithNotch.Utilities;

namespace WithNotch.ViewModels;

/// <summary>Métricas del sistema con historial para gráficas.</summary>
public sealed class SystemViewModel : ObservableObject, IDisposable
{
    private const double GraphWidth = 220;
    private const double GraphHeight = 46;
    private readonly SystemMonitorService _monitor;
    private readonly Dispatcher _dispatcher;
    private readonly HistoryBuffer _cpuHistory = new(60);
    private readonly HistoryBuffer _downHistory = new(60);
    private readonly HistoryBuffer _upHistory = new(60);

    private double _cpuPercent;
    private double _memoryPercent;
    private string _memoryText = "0 B / 0 B";
    private double _networkDown;
    private double _networkUp;
    private string _downText = "0 B/s";
    private string _upText = "0 B/s";
    private string _adapterText = "Sin conexión";
    private int _batteryPercent;
    private bool _hasBattery = true;
    private bool _isCharging;
    private string _batteryText = "—";
    private string _batteryDetail = "Sin batería";
    private string _uptimeText = "—";
    private string _clockText = DateTime.Now.ToString("HH:mm", CultureInfo.GetCultureInfo("es-ES"));
    private PointCollection _cpuPoints = new();
    private PointCollection _cpuArea = new();
    private PointCollection _downPoints = new();
    private PointCollection _downArea = new();
    private PointCollection _upPoints = new();

    public SystemViewModel(SystemMonitorService monitor)
    {
        _monitor = monitor;
        _dispatcher = Dispatcher.CurrentDispatcher;
        _monitor.SnapshotReady += (_, snapshot) => _dispatcher.BeginInvoke(() => Apply(snapshot));
        OpenTaskManagerCommand = new RelayCommand(() => Open("taskmgr.exe"));
        OpenNetworkSettingsCommand = new RelayCommand(() => Open("ms-settings:network"));
        OpenPowerSettingsCommand = new RelayCommand(() => Open("ms-settings:batterysaver"));
        OpenSoundSettingsCommand = new RelayCommand(() => Open("ms-settings:sound"));
    }

    public RelayCommand OpenTaskManagerCommand { get; }
    public RelayCommand OpenNetworkSettingsCommand { get; }
    public RelayCommand OpenPowerSettingsCommand { get; }
    public RelayCommand OpenSoundSettingsCommand { get; }

    public double CpuPercent
    {
        get => _cpuPercent;
        private set
        {
            if (SetProperty(ref _cpuPercent, value))
            {
                OnPropertyChanged(nameof(CpuPercentText));
            }
        }
    }

    public string CpuPercentText => $"{Math.Round(CpuPercent):0}%";

    public double MemoryPercent
    {
        get => _memoryPercent;
        private set
        {
            if (SetProperty(ref _memoryPercent, value))
            {
                OnPropertyChanged(nameof(MemoryPercentText));
            }
        }
    }

    public string MemoryPercentText => $"{Math.Round(MemoryPercent):0}%";

    public string MemoryText
    {
        get => _memoryText;
        private set => SetProperty(ref _memoryText, value);
    }

    public double NetworkDown
    {
        get => _networkDown;
        private set => SetProperty(ref _networkDown, value);
    }

    public double NetworkUp
    {
        get => _networkUp;
        private set => SetProperty(ref _networkUp, value);
    }

    public string DownText
    {
        get => _downText;
        private set => SetProperty(ref _downText, value);
    }

    public string UpText
    {
        get => _upText;
        private set => SetProperty(ref _upText, value);
    }

    public string AdapterText
    {
        get => _adapterText;
        private set => SetProperty(ref _adapterText, value);
    }

    public int BatteryPercent
    {
        get => _batteryPercent;
        private set
        {
            if (SetProperty(ref _batteryPercent, value))
            {
                OnPropertyChanged(nameof(BatteryPercentText));
            }
        }
    }

    public string BatteryPercentText => HasBattery ? $"{BatteryPercent}%" : "—";

    public bool HasBattery
    {
        get => _hasBattery;
        private set
        {
            if (SetProperty(ref _hasBattery, value))
            {
                OnPropertyChanged(nameof(BatteryPercentText));
            }
        }
    }

    public bool IsCharging
    {
        get => _isCharging;
        private set
        {
            if (SetProperty(ref _isCharging, value))
            {
                OnPropertyChanged(nameof(ChargeGlyph), nameof(BatteryStateText));
            }
        }
    }

    public string ChargeGlyph => IsCharging ? "\uE945" : "\uE83F";

    public string BatteryText
    {
        get => _batteryText;
        private set => SetProperty(ref _batteryText, value);
    }

    public string BatteryDetail
    {
        get => _batteryDetail;
        private set
        {
            if (SetProperty(ref _batteryDetail, value))
            {
                OnPropertyChanged(nameof(BatteryStateText));
            }
        }
    }

    public string BatteryStateText => HasBattery
        ? IsCharging ? "Cargando" : BatteryDetail
        : "Sin batería";

    public string UptimeText
    {
        get => _uptimeText;
        private set => SetProperty(ref _uptimeText, value);
    }

    public string ClockText
    {
        get => _clockText;
        private set => SetProperty(ref _clockText, value);
    }

    public PointCollection CpuPoints
    {
        get => _cpuPoints;
        private set => SetProperty(ref _cpuPoints, value);
    }

    public PointCollection CpuArea
    {
        get => _cpuArea;
        private set => SetProperty(ref _cpuArea, value);
    }

    public PointCollection DownPoints
    {
        get => _downPoints;
        private set => SetProperty(ref _downPoints, value);
    }

    public PointCollection DownArea
    {
        get => _downArea;
        private set => SetProperty(ref _downArea, value);
    }

    public PointCollection UpPoints
    {
        get => _upPoints;
        private set => SetProperty(ref _upPoints, value);
    }

    private void Apply(SystemSnapshot snapshot)
    {
        CpuPercent = snapshot.CpuPercent;
        MemoryPercent = snapshot.MemoryPercent;
        MemoryText = $"{Fmt.Bytes(snapshot.MemoryUsedBytes)} / {Fmt.Bytes(snapshot.MemoryTotalBytes)}";
        NetworkDown = snapshot.NetworkDownBytesPerSecond;
        NetworkUp = snapshot.NetworkUpBytesPerSecond;
        DownText = Fmt.Rate(snapshot.NetworkDownBytesPerSecond);
        UpText = Fmt.Rate(snapshot.NetworkUpBytesPerSecond);
        UptimeText = Fmt.Uptime(snapshot.Uptime);
        ClockText = snapshot.Timestamp.ToLocalTime().ToString("HH:mm", CultureInfo.GetCultureInfo("es-ES"));

        var adapters = _monitor.ActiveAdapterNames;
        AdapterText = adapters.Count == 0 ? "Sin conexión" : string.Join(" · ", adapters);

        _cpuHistory.Add(snapshot.CpuPercent);
        _downHistory.Add(snapshot.NetworkDownBytesPerSecond);
        _upHistory.Add(snapshot.NetworkUpBytesPerSecond);

        CpuPoints = Sparkline.Build(_cpuHistory.Snapshot(), GraphWidth, GraphHeight, 100);
        CpuArea = Sparkline.BuildArea(_cpuHistory.Snapshot(), GraphWidth, GraphHeight, 100);

        var downValues = _downHistory.Snapshot();
        var upValues = _upHistory.Snapshot();
        var networkMax = Math.Max(32 * 1024, Math.Max(downValues.DefaultIfEmpty(0).Max(), upValues.DefaultIfEmpty(0).Max()));
        DownPoints = Sparkline.Build(downValues, GraphWidth, GraphHeight, networkMax);
        DownArea = Sparkline.BuildArea(downValues, GraphWidth, GraphHeight, networkMax);
        UpPoints = Sparkline.Build(upValues, GraphWidth, GraphHeight, networkMax);

        HasBattery = snapshot.BatteryPercent.HasValue;
        BatteryPercent = snapshot.BatteryPercent ?? 0;
        IsCharging = snapshot.IsCharging;

        if (snapshot.BatteryPercent is { } percent)
        {
            BatteryText = $"{percent}%";
            BatteryDetail = snapshot.IsCharging
                ? percent >= 100 ? "Completa y conectada" : "Cargando"
                : snapshot.BatteryMinutesRemaining is { } minutes
                    ? $"{Fmt.ShortDuration(TimeSpan.FromMinutes(minutes))} restantes"
                    : snapshot.IsOnAcPower ? "Conectada a la corriente" : "Descargando";
        }
        else
        {
            BatteryText = "—";
            BatteryDetail = "Sin batería";
        }
    }

    private static void Open(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo abrir {target}: {ex.Message}");
        }
    }

    public void Dispose()
    {
    }
}
