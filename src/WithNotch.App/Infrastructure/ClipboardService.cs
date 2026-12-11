using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WithNotch.Core;
using WithNotch.Core.Models;
using WithNotch.Core.Utilities;

namespace WithNotch.Infrastructure;

public enum ClipboardKind
{
    Text,
    Image,
    Files
}

public sealed class ClipboardEntry : ObservableObject
{
    private bool _isPinned;

    public Guid Id { get; init; } = Guid.NewGuid();
    public ClipboardKind Kind { get; init; }
    public string? Text { get; init; }
    public string[]? Files { get; init; }
    public ImageSource? Image { get; init; }
    public DateTimeOffset CapturedAt { get; init; } = DateTimeOffset.Now;
    public string Preview { get; init; } = string.Empty;

    public bool IsPinned
    {
        get => _isPinned;
        set => SetProperty(ref _isPinned, value);
    }

    public bool IsImage => Kind == ClipboardKind.Image && Image is not null;

    public string KindLabel => Kind switch
    {
        ClipboardKind.Text => "Texto",
        ClipboardKind.Image => "Imagen",
        _ => Files is { Length: 1 } ? "Archivo" : "Archivos"
    };

    public string TimeText => Fmt.RelativeTime(CapturedAt);

    public string MetaText => IsPinned ? $"{KindLabel} · fijado" : KindLabel;
}

/// <summary>Historial del portapapeles con listener nativo, fijados persistentes y peeks.</summary>
public sealed class ClipboardService : IDisposable
{
    private const int MaxImagePersistBytes = 8 * 1024 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly AppSettings _settings;
    private readonly ObservableCollection<ClipboardEntry> _items = new();
    private DateTimeOffset _suppressUntil;
    private IntPtr _hwnd;
    private bool _attached;

    public ClipboardService(AppSettings settings)
    {
        _settings = settings;
        IsCaptureEnabled = settings.ClipboardCapture;
        Items = new ReadOnlyObservableCollection<ClipboardEntry>(_items);
    }

    public ReadOnlyObservableCollection<ClipboardEntry> Items { get; }

    public bool IsCaptureEnabled { get; private set; }

    public event EventHandler<ClipboardEntry>? Captured;

    public void Attach(IntPtr hwnd)
    {
        _hwnd = hwnd;
        if (!_attached && NativeMethods.AddClipboardFormatListener(hwnd))
        {
            _attached = true;
        }

        LoadPinned();
    }

    public void SetCaptureEnabled(bool enabled)
    {
        IsCaptureEnabled = enabled;
        _settings.ClipboardCapture = enabled;
    }

    public void HandleClipboardUpdate()
    {
        if (!IsCaptureEnabled || DateTimeOffset.UtcNow < _suppressUntil)
        {
            return;
        }

        try
        {
            IDataObject? data = null;
            for (var attempt = 0; attempt < 3 && data is null; attempt++)
            {
                try
                {
                    data = Clipboard.GetDataObject();
                }
                catch (COMException)
                {
                    Thread.Sleep(25);
                }
            }

            if (data is null)
            {
                return;
            }

            if (data.GetDataPresent(DataFormats.FileDrop) &&
                data.GetData(DataFormats.FileDrop) is string[] files &&
                files.Length > 0)
            {
                AddFiles(files);
                return;
            }
            if (data.GetDataPresent(DataFormats.Bitmap))
            {
                var image = Clipboard.GetImage();
                if (image is not null)
                {
                    if (!image.IsFrozen && image.CanFreeze)
                    {
                        image.Freeze();
                    }

                    AddImage(image);
                    return;
                }
            }

            if (data.GetDataPresent(DataFormats.UnicodeText) &&
                data.GetData(DataFormats.UnicodeText) is string text &&
                !string.IsNullOrWhiteSpace(text))
            {
                AddText(text);
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo leer el portapapeles: {ex.Message}");
        }
    }

    private void AddText(string text)
    {
        if (_items.Count > 0 && _items[0].Kind == ClipboardKind.Text &&
            string.Equals(_items[0].Text, text, StringComparison.Ordinal))
        {
            return;
        }

        var entry = new ClipboardEntry
        {
            Kind = ClipboardKind.Text,
            Text = text,
            Preview = Fmt.Truncate(Fmt.OneLine(text), 120),
            CapturedAt = DateTimeOffset.Now
        };

        Insert(entry);
    }

    private void AddFiles(string[] files)
    {
        var valid = files.Where(file => File.Exists(file) || Directory.Exists(file)).ToArray();
        if (valid.Length == 0)
        {
            return;
        }

        if (_items.Count > 0 && _items[0].Kind == ClipboardKind.Files &&
            _items[0].Files is { } previous &&
            previous.SequenceEqual(valid, StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        var preview = valid.Length == 1
            ? Path.GetFileName(valid[0])
            : $"{valid.Length} archivos · {string.Join(", ", valid.Take(2).Select(Path.GetFileName))}";

        var entry = new ClipboardEntry
        {
            Kind = ClipboardKind.Files,
            Files = valid,
            Preview = Fmt.Truncate(preview, 120),
            CapturedAt = DateTimeOffset.Now
        };

        Insert(entry);
    }

    private void AddImage(ImageSource image)
    {
        var entry = new ClipboardEntry
        {
            Kind = ClipboardKind.Image,
            Image = image,
            Preview = $"Imagen {image.Width:0} × {image.Height:0}",
            CapturedAt = DateTimeOffset.Now
        };

        Insert(entry);
    }

    private void Insert(ClipboardEntry entry)
    {
        _items.Insert(0, entry);
        Trim();
        Captured?.Invoke(this, entry);
    }

    private void Trim()
    {
        while (_items.Count > _settings.ClipboardLimit)
        {
            var index = _items.Count - 1;
            while (index >= 0 && _items[index].IsPinned)
            {
                index--;
            }

            if (index < 0)
            {
                break;
            }

            _items.RemoveAt(index);
        }
    }

    public bool CopyToClipboard(ClipboardEntry entry)
    {
        try
        {
            _suppressUntil = DateTimeOffset.UtcNow.AddMilliseconds(800);
            switch (entry.Kind)
            {
                case ClipboardKind.Text when entry.Text is not null:
                    Clipboard.SetText(entry.Text);
                    break;
                case ClipboardKind.Files when entry.Files is { Length: > 0 }:
                    var collection = new StringCollection();
                    collection.AddRange(entry.Files);
                    Clipboard.SetFileDropList(collection);
                    break;
                case ClipboardKind.Image when entry.Image is BitmapSource bitmap:
                    Clipboard.SetImage(bitmap);
                    break;
            }

            var index = _items.IndexOf(entry);
            if (index > 0)
            {
                _items.Move(index, 0);
            }

            return true;
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo escribir en el portapapeles: {ex.Message}");
            return false;
        }
    }

    public void TogglePin(ClipboardEntry entry)
    {
        entry.IsPinned = !entry.IsPinned;
        if (entry.IsPinned)
        {
            PersistImage(entry);
        }
        else
        {
            DeletePersistedImage(entry.Id);
        }

        SavePinned();
    }

    public void Remove(ClipboardEntry entry)
    {
        _items.Remove(entry);
        DeletePersistedImage(entry.Id);
        SavePinned();
    }

    public void ClearUnpinned()
    {
        foreach (var entry in _items.Where(entry => !entry.IsPinned).ToList())
        {
            _items.Remove(entry);
        }

        SavePinned();
    }

    private void PersistImage(ClipboardEntry entry)
    {
        if (!_settings.ClipboardPersistPinned || entry.Kind != ClipboardKind.Image || entry.Image is not BitmapSource bitmap)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(AppPaths.ClipboardPins);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            var path = Path.Combine(AppPaths.ClipboardPins, $"{entry.Id:N}.png");
            long length;
            using (var stream = File.Create(path))
            {
                encoder.Save(stream);
                length = stream.Length;
            }

            if (length > MaxImagePersistBytes)
            {
                File.Delete(path);
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo guardar la imagen fijada: {ex.Message}");
        }
    }

    private void DeletePersistedImage(Guid id)
    {
        try
        {
            var path = Path.Combine(AppPaths.ClipboardPins, $"{id:N}.png");
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Ignorar.
        }
    }

    private void SavePinned()
    {
        if (!_settings.ClipboardPersistPinned)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(AppPaths.Root);
            var pinned = _items.Where(entry => entry.IsPinned).Select(entry => new ClipboardEntryDto
            {
                Id = entry.Id,
                Kind = entry.Kind,
                Text = entry.Text,
                Files = entry.Files,
                CapturedAt = entry.CapturedAt,
                HasImage = entry.Kind == ClipboardKind.Image
            }).ToList();

            var json = JsonSerializer.Serialize(pinned, JsonOptions);
            var temp = AppPaths.ClipboardFile + ".tmp";
            File.WriteAllText(temp, json);
            File.Move(temp, AppPaths.ClipboardFile, true);
        }
        catch (Exception ex)
        {
            Logger.Error("No se pudo guardar el portapapeles fijado.", ex);
        }
    }

    private void LoadPinned()
    {
        if (!_settings.ClipboardPersistPinned || !File.Exists(AppPaths.ClipboardFile))
        {
            return;
        }

        try
        {
            var json = File.ReadAllText(AppPaths.ClipboardFile);
            var entries = JsonSerializer.Deserialize<List<ClipboardEntryDto>>(json, JsonOptions) ?? new();
            foreach (var dto in entries.OrderByDescending(entry => entry.CapturedAt))
            {
                if (_items.Any(existing => existing.Id == dto.Id))
                {
                    continue;
                }

                ImageSource? image = null;
                if (dto.HasImage)
                {
                    var path = Path.Combine(AppPaths.ClipboardPins, $"{dto.Id:N}.png");
                    if (File.Exists(path))
                    {
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.UriSource = new Uri(path);
                        bitmap.EndInit();
                        bitmap.Freeze();
                        image = bitmap;
                    }
                }

                if (dto.Kind == ClipboardKind.Image && image is null)
                {
                    continue;
                }

                var entry = new ClipboardEntry
                {
                    Id = dto.Id,
                    Kind = dto.Kind,
                    Text = dto.Text,
                    Files = dto.Files,
                    Image = image,
                    CapturedAt = dto.CapturedAt,
                    Preview = BuildPreview(dto, image),
                    IsPinned = true
                };

                _items.Add(entry);
            }
        }
        catch (Exception ex)
        {
            Logger.Error("No se pudo cargar el portapapeles fijado.", ex);
        }
    }

    private static string BuildPreview(ClipboardEntryDto dto, ImageSource? image)
    {
        return dto.Kind switch
        {
            ClipboardKind.Text => Fmt.Truncate(Fmt.OneLine(dto.Text ?? string.Empty), 120),
            ClipboardKind.Files => dto.Files is { Length: > 0 }
                ? Fmt.Truncate(string.Join(", ", dto.Files.Select(Path.GetFileName)), 120)
                : "Archivos",
            _ => image is null ? "Imagen" : $"Imagen {image.Width:0} × {image.Height:0}"
        };
    }

    public void Dispose()
    {
        if (_attached)
        {
            NativeMethods.RemoveClipboardFormatListener(_hwnd);
            _attached = false;
        }

        SavePinned();
    }

    private sealed class ClipboardEntryDto
    {
        public Guid Id { get; set; }
        public ClipboardKind Kind { get; set; }
        public string? Text { get; set; }
        public string[]? Files { get; set; }
        public DateTimeOffset CapturedAt { get; set; }
        public bool HasImage { get; set; }
    }
}
