using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace WithNotch.Controls;

/// <summary>Ecualizador animado ligero para la isla y el reproductor.</summary>
public sealed class EqualizerControl : FrameworkElement
{
    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(
        nameof(IsActive), typeof(bool), typeof(EqualizerControl),
        new PropertyMetadata(false, OnIsActiveChanged));

    public static readonly DependencyProperty BarBrushProperty = DependencyProperty.Register(
        nameof(BarBrush), typeof(Brush), typeof(EqualizerControl),
        new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    private readonly DispatcherTimer _timer;
    private double _phase;

    public EqualizerControl()
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
        _timer.Tick += (_, _) =>
        {
            _phase += 0.33;
            InvalidateVisual();
        };
    }

    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public Brush BarBrush
    {
        get => (Brush)GetValue(BarBrushProperty);
        set => SetValue(BarBrushProperty, value);
    }

    private static void OnIsActiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (EqualizerControl)d;
        if (e.NewValue is true)
        {
            control._phase = 0;
            control._timer.Start();
        }
        else
        {
            control._timer.Stop();
        }

        control.InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0)
        {
            return;
        }

        const int bars = 4;
        var gap = Math.Max(1.5, ActualWidth * 0.09);
        var barWidth = Math.Max(1.5, (ActualWidth - gap * (bars - 1)) / bars);
        var radius = barWidth / 2;
        var heights = new double[bars];

        for (var i = 0; i < bars; i++)
        {
            var wave = Math.Abs(Math.Sin(_phase + i * 1.35));
            var factor = IsActive ? 0.28 + wave * 0.72 : 0.22 + (i % 2) * 0.14;
            heights[i] = Math.Max(2, ActualHeight * factor);
        }

        for (var i = 0; i < bars; i++)
        {
            var x = i * (barWidth + gap);
            var y = (ActualHeight - heights[i]) / 2;
            dc.DrawRoundedRectangle(BarBrush, null, new Rect(x, y, barWidth, heights[i]), radius, radius);
        }
    }
}
