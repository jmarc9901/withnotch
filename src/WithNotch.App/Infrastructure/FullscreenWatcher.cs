using System.Text;
using System.Windows.Forms;

namespace WithNotch.Infrastructure;

/// <summary>Oculta la isla cuando una aplicación ocupa toda la pantalla.</summary>
public sealed class FullscreenWatcher : IDisposable
{
    private readonly SettingsStore _settings;
    private readonly System.Threading.Timer _timer;
    private bool _hidden;

    public FullscreenWatcher(SettingsStore settings)
    {
        _settings = settings;
        _timer = new System.Threading.Timer(_ => Check(), null, 2500, 1400);
    }

    public bool IsHidden => _hidden;

    public event EventHandler<bool>? HiddenChanged;

    private void Check()
    {
        var hidden = false;
        try
        {
            if (_settings.Settings.AutoHideFullscreen)
            {
                hidden = IsFullscreenAppForeground();
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo comprobar pantalla completa: {ex.Message}");
        }

        if (hidden == _hidden)
        {
            return;
        }

        _hidden = hidden;
        HiddenChanged?.Invoke(this, hidden);
    }

    private bool IsFullscreenAppForeground()
    {
        var hwnd = NativeMethods.GetForegroundWindow();
        if (hwnd == IntPtr.Zero)
        {
            return false;
        }

        NativeMethods.GetWindowThreadProcessId(hwnd, out var processId);
        if (processId == Environment.ProcessId)
        {
            return false;
        }

        var className = new StringBuilder(256);
        NativeMethods.GetClassName(hwnd, className, className.Capacity);
        var name = className.ToString();
        if (name is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "MultitaskingViewFrame")
        {
            return false;
        }

        var screen = MonitorService.Resolve(_settings.Settings.MonitorDeviceName);

        var rect = new NativeMethods.RECT();
        var hr = NativeMethods.DwmGetWindowAttribute(
            hwnd,
            NativeMethods.DWMWA_EXTENDED_FRAME_BOUNDS,
            out rect,
            System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.RECT>());

        if (hr != 0)
        {
            if (!NativeMethods.GetWindowRect(hwnd, out rect))
            {
                return false;
            }
        }

        const int tolerance = 3;
        var bounds = screen.Bounds;
        return rect.Left <= bounds.Left + tolerance &&
               rect.Top <= bounds.Top + tolerance &&
               rect.Right >= bounds.Right - tolerance &&
               rect.Bottom >= bounds.Bottom - tolerance;
    }

    public void Dispose() => _timer.Dispose();
}
