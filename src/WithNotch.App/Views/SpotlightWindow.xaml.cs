using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using WithNotch.Infrastructure;
using WithNotch.ViewModels;
using Forms = System.Windows.Forms;

namespace WithNotch.Views;

/// <summary>Foco accesible: atenúa la pantalla y resalta la zona del cursor.</summary>
public partial class SpotlightWindow : Window
{
    private readonly OverlaysViewModel _overlays;
    private readonly DispatcherTimer _timer;
    private IntPtr _hwnd;
    private bool _enabled;

    public SpotlightWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        _overlays = viewModel.Overlays;
        _overlays.PropertyChanged += OnOverlayPropertyChanged;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        _timer.Tick += (_, _) => UpdateSpotlight();

        SourceInitialized += OnSourceInitialized;
        Loaded += (_, _) => UpdateSpotlight();
    }

    public void SetEnabled(bool enabled)
    {
        _enabled = enabled;
        if (enabled)
        {
            if (!IsVisible)
            {
                Show();
            }

            Reposition();
            _timer.Start();
            UpdateSpotlight();
        }
        else
        {
            _timer.Stop();
            Hide();
        }
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.ApplyClickThrough(_hwnd);
        NativeMethods.ApplyToolWindow(_hwnd);
        Reposition();
        if (!_enabled)
        {
            Hide();
        }
    }

    private void OnOverlayPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(OverlaysViewModel.SpotlightRadius)
            or nameof(OverlaysViewModel.SpotlightDim)
            or nameof(OverlaysViewModel.SpotlightRing))
        {
            UpdateSpotlight();
        }
    }

    private void Reposition()
    {
        if (_hwnd == IntPtr.Zero)
        {
            return;
        }

        try
        {
            var bounds = Forms.SystemInformation.VirtualScreen;
            NativeMethods.SetWindowPos(
                _hwnd,
                NativeMethods.HWND_TOPMOST,
                bounds.Left,
                bounds.Top,
                bounds.Width,
                bounds.Height,
                NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo posicionar el foco: {ex.Message}");
        }
    }

    private void UpdateSpotlight()
    {
        if (!_enabled || _hwnd == IntPtr.Zero)
        {
            return;
        }

        try
        {
            if (!NativeMethods.GetCursorPos(out var point) ||
                !NativeMethods.GetWindowRect(_hwnd, out var windowRect))
            {
                return;
            }

            var dpi = NativeMethods.GetDpiForWindow(_hwnd);
            var scale = dpi > 0 ? dpi / 96.0 : 1.0;
            var centerX = (point.X - windowRect.Left) / scale;
            var centerY = (point.Y - windowRect.Top) / scale;
            var width = RootCanvas.ActualWidth > 0 ? RootCanvas.ActualWidth : Math.Max(1, windowRect.Width / scale);
            var height = RootCanvas.ActualHeight > 0 ? RootCanvas.ActualHeight : Math.Max(1, windowRect.Height / scale);
            var radius = Math.Max(20, _overlays.SpotlightRadius);

            var geometry = new GeometryGroup { FillRule = FillRule.EvenOdd };
            geometry.Children.Add(new RectangleGeometry(new Rect(0, 0, width, height)));
            geometry.Children.Add(new EllipseGeometry(new Point(centerX, centerY), radius, radius));
            DimPath.Data = geometry;
            DimPath.Opacity = _overlays.SpotlightDim;

            var visible = _overlays.SpotlightRing ? Visibility.Visible : Visibility.Collapsed;
            Ring.Visibility = visible;
            RingGlow.Visibility = visible;

            Ring.Width = radius * 2;
            Ring.Height = radius * 2;
            RingGlow.Width = radius * 2;
            RingGlow.Height = radius * 2;
            Canvas.SetLeft(Ring, centerX - radius);
            Canvas.SetTop(Ring, centerY - radius);
            Canvas.SetLeft(RingGlow, centerX - radius);
            Canvas.SetTop(RingGlow, centerY - radius);
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo actualizar el foco: {ex.Message}");
        }
    }
}
