using System.Windows;
using System.Windows.Media;

namespace WithNotch.Controls;

/// <summary>Mira configurable dibujada con vectores (sin imágenes ni cursores del sistema).</summary>
public sealed class CrosshairControl : FrameworkElement
{
    public static readonly DependencyProperty StrokeBrushProperty = DependencyProperty.Register(
        nameof(StrokeBrush), typeof(Brush), typeof(CrosshairControl),
        new FrameworkPropertyMetadata(Brushes.LimeGreen, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ArmLengthProperty = DependencyProperty.Register(
        nameof(ArmLength), typeof(double), typeof(CrosshairControl),
        new FrameworkPropertyMetadata(12.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
        nameof(Gap), typeof(double), typeof(CrosshairControl),
        new FrameworkPropertyMetadata(5.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(
        nameof(Thickness), typeof(double), typeof(CrosshairControl),
        new FrameworkPropertyMetadata(2.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShowDotProperty = DependencyProperty.Register(
        nameof(ShowDot), typeof(bool), typeof(CrosshairControl),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public Brush StrokeBrush
    {
        get => (Brush)GetValue(StrokeBrushProperty);
        set => SetValue(StrokeBrushProperty, value);
    }

    public double ArmLength
    {
        get => (double)GetValue(ArmLengthProperty);
        set => SetValue(ArmLengthProperty, value);
    }

    public double Gap
    {
        get => (double)GetValue(GapProperty);
        set => SetValue(GapProperty, value);
    }

    public double Thickness
    {
        get => (double)GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }

    public bool ShowDot
    {
        get => (bool)GetValue(ShowDotProperty);
        set => SetValue(ShowDotProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        var cx = ActualWidth / 2;
        var cy = ActualHeight / 2;
        var arm = Math.Max(2, ArmLength);
        var gap = Math.Max(0, Gap);
        var thickness = Math.Max(1, Thickness);

        var outline = new Pen(new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)), thickness + 2);
        outline.Freeze();
        var stroke = new Pen(StrokeBrush, thickness);
        stroke.Freeze();

        DrawArm(dc, outline, cx, cy, arm, gap, vertical: true);
        DrawArm(dc, stroke, cx, cy, arm, gap, vertical: true);
        DrawArm(dc, outline, cx, cy, arm, gap, vertical: false);
        DrawArm(dc, stroke, cx, cy, arm, gap, vertical: false);

        if (ShowDot)
        {
            dc.DrawEllipse(StrokeBrush, null, new Point(cx, cy), thickness * 1.15, thickness * 1.15);
        }
    }

    private static void DrawArm(DrawingContext dc, Pen pen, double cx, double cy, double arm, double gap, bool vertical)
    {
        if (vertical)
        {
            dc.DrawLine(pen, new Point(cx, cy - gap - arm), new Point(cx, cy - gap));
            dc.DrawLine(pen, new Point(cx, cy + gap), new Point(cx, cy + gap + arm));
        }
        else
        {
            dc.DrawLine(pen, new Point(cx - gap - arm, cy), new Point(cx - gap, cy));
            dc.DrawLine(pen, new Point(cx + gap, cy), new Point(cx + gap + arm, cy));
        }
    }
}
