using System.Windows;
using System.Windows.Media;

namespace WithNotch.Utilities;

/// <summary>Construcción de polilíneas para gráficas miniatura.</summary>
public static class Sparkline
{
    public static PointCollection Build(IReadOnlyList<double> values, double width, double height, double maxValue = 0)
    {
        var points = new PointCollection();
        if (values.Count == 0)
        {
            points.Freeze();
            return points;
        }

        var max = maxValue > 0 ? maxValue : Math.Max(1, values.Max());
        var step = values.Count > 1 ? width / (values.Count - 1) : 0;
        for (var i = 0; i < values.Count; i++)
        {
            var normalized = Math.Clamp(values[i] / max, 0, 1);
            var x = values.Count > 1 ? i * step : width / 2;
            var y = height - normalized * height;
            points.Add(new Point(x, y));
        }

        points.Freeze();
        return points;
    }

    public static PointCollection BuildArea(IReadOnlyList<double> values, double width, double height, double maxValue = 0)
    {
        var line = Build(values, width, height, maxValue);
        var area = new PointCollection { new Point(0, height) };
        foreach (var point in line)
        {
            area.Add(point);
        }

        area.Add(new Point(width, height));
        area.Freeze();
        return area;
    }
}
