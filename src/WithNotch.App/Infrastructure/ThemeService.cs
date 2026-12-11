using System.Windows;
using System.Windows.Media;
using WithNotch.Core.Models;

namespace WithNotch.Infrastructure;

public sealed record AccentPreset(string Key, string Label, Color Start, Color End)
{
    public LinearGradientBrush Gradient { get; } = CreateGradient(Start, End);

    private static LinearGradientBrush CreateGradient(Color start, Color end)
    {
        var brush = new LinearGradientBrush(start, end, new Point(0, 0), new Point(1, 1));
        brush.Freeze();
        return brush;
    }
}

/// <summary>Aplica la paleta y el nivel de vidrio en tiempo real.</summary>
public sealed class ThemeService
{
    public static readonly IReadOnlyList<AccentPreset> Presets = new[]
    {
        new AccentPreset("Aurora", "Aurora", Color.FromRgb(0x7C, 0x5C, 0xFF), Color.FromRgb(0x22, 0xD3, 0xEE)),
        new AccentPreset("Ember", "Ember", Color.FromRgb(0xFF, 0x6B, 0x4A), Color.FromRgb(0xFF, 0x3D, 0x9A)),
        new AccentPreset("Mint", "Menta", Color.FromRgb(0x34, 0xD3, 0x99), Color.FromRgb(0x22, 0xD3, 0xEE)),
        new AccentPreset("Gold", "Oro", Color.FromRgb(0xFB, 0xBF, 0x24), Color.FromRgb(0xF9, 0x73, 0x16)),
        new AccentPreset("Neon", "Neón", Color.FromRgb(0xF4, 0x72, 0xB6), Color.FromRgb(0x8B, 0x5C, 0xF6))
    };

    public AccentPreset Current { get; private set; } = Presets[0];

    public void Apply(AppSettings settings)
    {
        ApplyAccent(settings.Accent);
        ApplyGlassOpacity(settings.GlassOpacity);
    }

    public AccentPreset ApplyAccent(string? key)
    {
        var preset = Presets.FirstOrDefault(p => p.Key.Equals(key, StringComparison.OrdinalIgnoreCase)) ?? Presets[0];
        Current = preset;

        var gradient = new LinearGradientBrush(preset.Start, preset.End, new Point(0, 0.5), new Point(1, 0.5));
        gradient.Freeze();

        Set("AccentGradientBrush", gradient);
        Set("AccentBrush", Frozen(preset.Start));
        Set("Accent2Brush", Frozen(preset.End));
        Set("AccentSoftBrush", Frozen(WithAlpha(preset.Start, 40)));
        Set("AccentBorderBrush", Frozen(WithAlpha(preset.Start, 82)));
        Set("AccentGlowBrush", Frozen(WithAlpha(preset.Start, 120)));
        Set("AccentTextBrush", Frozen(Brighten(preset.Start)));
        return preset;
    }

    public void ApplyGlassOpacity(double opacity)
    {
        var alpha = (byte)Math.Round(Math.Clamp(opacity, 0.55, 0.99) * 255);
        Set("ShellBrush", Frozen(Color.FromArgb(alpha, 0x0B, 0x0D, 0x13)));
        Set("ShellOpaqueBrush", Frozen(Color.FromArgb(255, 0x0B, 0x0D, 0x13)));
    }

    private static Color WithAlpha(Color color, byte alpha) => Color.FromArgb(alpha, color.R, color.G, color.B);

    private static Color Brighten(Color color)
    {
        static byte Lift(byte value) => (byte)Math.Min(255, value + 46);
        return Color.FromRgb(Lift(color.R), Lift(color.G), Lift(color.B));
    }

    private static SolidColorBrush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static void Set(string key, object value)
    {
        if (Application.Current is { } app)
        {
            app.Resources[key] = value;
        }
    }
}
