using System.Windows.Forms;

namespace WithNotch.Infrastructure;

public sealed record MonitorOption(string DeviceName, string DisplayName, bool IsPrimary);

/// <summary>Pantallas disponibles y su escala efectiva.</summary>
public static class MonitorService
{
    public static IReadOnlyList<MonitorOption> GetMonitors()
        => Screen.AllScreens
            .Select(screen => new MonitorOption(
                screen.DeviceName,
                $"{(screen.Primary ? "Principal" : "Secundaria")} · {screen.Bounds.Width}×{screen.Bounds.Height}",
                screen.Primary))
            .OrderByDescending(m => m.IsPrimary)
            .ToList();

    public static Screen Resolve(string? deviceName)
    {
        var screens = Screen.AllScreens;
        if (!string.IsNullOrWhiteSpace(deviceName))
        {
            var match = screens.FirstOrDefault(s => s.DeviceName.Equals(deviceName, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                return match;
            }
        }

        return Screen.PrimaryScreen ?? screens.First();
    }

    public static double GetScale(Screen screen)
    {
        try
        {
            var center = new NativeMethods.POINT
            {
                X = screen.Bounds.Left + screen.Bounds.Width / 2,
                Y = screen.Bounds.Top + screen.Bounds.Height / 2
            };

            var monitor = NativeMethods.MonitorFromPoint(center, NativeMethods.MONITOR_DEFAULTTONEAREST);
            if (monitor != IntPtr.Zero &&
                NativeMethods.GetDpiForMonitor(monitor, 0, out var dpiX, out _) == 0 &&
                dpiX > 0)
            {
                return dpiX / 96.0;
            }
        }
        catch
        {
            // Fallback abajo.
        }

        try
        {
            using var graphics = System.Drawing.Graphics.FromHwnd(IntPtr.Zero);
            return graphics.DpiX / 96.0;
        }
        catch
        {
            return 1.0;
        }
    }
}
