using System.Collections.ObjectModel;
using System.Windows.Threading;
using WithNotch.Core.Models;
using WithNotch.Core.Utilities;

namespace WithNotch.Infrastructure;

/// <summary>Detecta descargas en curso vigilando archivos parciales de navegadores.</summary>
public sealed class DownloadMonitorService : IDisposable
{
    private readonly Dispatcher _dispatcher;
    private readonly System.Threading.Timer _timer;
    private readonly Dictionary<string, TrackedDownload> _tracked = new(StringComparer.OrdinalIgnoreCase);
    private int _scanning;

    public DownloadMonitorService()
    {
        _dispatcher = Dispatcher.CurrentDispatcher;
        DownloadsPath = AppPaths.Downloads;
        _timer = new System.Threading.Timer(_ => Scan(), null, Timeout.Infinite, Timeout.Infinite);
    }

    public string DownloadsPath { get; }

    public ObservableCollection<DownloadItem> Active { get; } = new();

    public ObservableCollection<DownloadItem> Recent { get; } = new();

    public event EventHandler<DownloadItem>? Completed;

    public void Start()
    {
        _timer.Change(1500, 1600);
    }

    private void Scan()
    {
        if (Interlocked.Exchange(ref _scanning, 1) == 1)
        {
            return;
        }

        try
        {
            var directory = DownloadsPath;
            if (!Directory.Exists(directory))
            {
                return;
            }

            var now = DateTimeOffset.Now;
            var found = new List<FoundFile>();
            foreach (var path in Directory.EnumerateFiles(directory, "*", SearchOption.TopDirectoryOnly))
            {
                if (!DownloadHeuristics.IsPartialFile(path))
                {
                    continue;
                }

                try
                {
                    var info = new FileInfo(path);
                    if (!info.Exists)
                    {
                        continue;
                    }

                    if (info.LastWriteTime < DateTime.Now.AddMinutes(-20))
                    {
                        continue;
                    }

                    if (info.Extension.Equals(".tmp", StringComparison.OrdinalIgnoreCase) && info.Length < 1024 * 1024)
                    {
                        continue;
                    }

                    found.Add(new FoundFile(path, info.Length, now));
                }
                catch
                {
                    // Archivo bloqueado o eliminado durante el escaneo.
                }
            }

            _dispatcher.BeginInvoke(() => ApplyScan(found, now));
        }
        catch (Exception ex)
        {
            Logger.Warn($"Error escaneando descargas: {ex.Message}");
        }
        finally
        {
            Interlocked.Exchange(ref _scanning, 0);
        }
    }

    private void ApplyScan(List<FoundFile> found, DateTimeOffset now)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var file in found)
        {
            seen.Add(file.Path);
            if (_tracked.TryGetValue(file.Path, out var tracked))
            {
                var elapsed = (now - tracked.LastUpdate).TotalSeconds;
                var delta = file.Size - tracked.LastSize;
                if (elapsed > 0.15 && delta >= 0)
                {
                    var instant = delta / elapsed;
                    tracked.Speed = tracked.Speed <= 0 ? instant : tracked.Speed * 0.55 + instant * 0.45;
                }

                tracked.LastSize = file.Size;
                tracked.LastUpdate = now;
                tracked.Item.ReportProgress(file.Size, tracked.Speed);
            }
            else
            {
                var item = new DownloadItem(file.Path, now);
                item.ReportProgress(file.Size, 0);
                _tracked[file.Path] = new TrackedDownload(item, file.Size, now);
                Active.Insert(0, item);
            }
        }

        foreach (var pair in _tracked.ToList())
        {
            if (seen.Contains(pair.Key))
            {
                continue;
            }

            var tracked = pair.Value;
            var finalName = DownloadHeuristics.CleanFileName(Path.GetFileName(pair.Key));
            var finalPath = Path.Combine(DownloadsPath, finalName);
            var completed = false;

            try
            {
                if (File.Exists(finalPath) && !DownloadHeuristics.IsPartialFile(finalPath))
                {
                    var finalSize = new FileInfo(finalPath).Length;
                    tracked.Item.ReportProgress(finalSize, 0);
                    tracked.Item.Complete();
                    Active.Remove(tracked.Item);
                    AddRecent(tracked.Item);
                    completed = true;
                }
            }
            catch
            {
                // Archivo aún en transición.
            }

            _tracked.Remove(pair.Key);
            if (!completed)
            {
                // El archivo temporal desapareció sin dejar el definitivo: la descarga se interrumpió.
                tracked.Item.Fail();
                Active.Remove(tracked.Item);
                Recent.Insert(0, tracked.Item);
            }
        }

        while (Recent.Count > 8)
        {
            Recent.RemoveAt(Recent.Count - 1);
        }
    }

    private void AddRecent(DownloadItem item)
    {
        Recent.Insert(0, item);
        Completed?.Invoke(this, item);
    }

    public void Dispose() => _timer.Dispose();

    private readonly record struct FoundFile(string Path, long Size, DateTimeOffset Timestamp);

    private sealed class TrackedDownload
    {
        public TrackedDownload(DownloadItem item, long size, DateTimeOffset now)
        {
            Item = item;
            LastSize = size;
            LastUpdate = now;
        }

        public DownloadItem Item { get; }
        public long LastSize { get; set; }
        public DateTimeOffset LastUpdate { get; set; }
        public double Speed { get; set; }
    }
}
