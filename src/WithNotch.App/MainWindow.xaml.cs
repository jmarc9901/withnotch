using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using WithNotch.Infrastructure;
using WithNotch.ViewModels;
using Forms = System.Windows.Forms;

namespace WithNotch;

/// <summary>Ventana transparente que hospeda la isla: posicionamiento, click-through y animaciones.</summary>
public partial class MainWindow : Window
{
    private const double CollapsedWidth = 420;
    private const double CollapsedHeight = 58;
    private const double ExpandedWidth = 840;
    private const double ExpandedHeight = 596;
    private const int WmNcHitTest = 0x0084;
    private const int HtTransparent = -1;

    private readonly MainViewModel _viewModel;
    private readonly ClipboardService _clipboard;
    private readonly SettingsStore _settings;
    private IntPtr _hwnd;
    private bool _closingToTray;

    public MainWindow(MainViewModel viewModel, ClipboardService clipboard, SettingsStore settings)
    {
        InitializeComponent();

        _viewModel = viewModel;
        _clipboard = clipboard;
        _settings = settings;
        DataContext = viewModel;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        Loaded += OnLoaded;
        SourceInitialized += OnSourceInitialized;
        Closing += OnClosing;
        PreviewKeyDown += OnPreviewKeyDown;
    }

    public event Action<IntPtr>? HwndReady;

    public bool AllowClose { get; set; }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ApplyIslandSize(animate: false);
        RepositionToMonitor();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        var source = HwndSource.FromHwnd(_hwnd);
        source?.AddHook(WindowHook);
        RepositionToMonitor();
        HwndReady?.Invoke(_hwnd);
    }

    private IntPtr WindowHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmNcHitTest && Island is not null && Island.IsVisible)
        {
            var raw = lParam.ToInt64();
            var x = (short)(raw & 0xFFFF);
            var y = (short)((raw >> 16) & 0xFFFF);

            try
            {
                var topLeft = Island.PointToScreen(new Point(0, 0));
                var bottomRight = Island.PointToScreen(new Point(Island.ActualWidth, Island.ActualHeight));
                const double margin = 1;
                if (x < topLeft.X - margin || x > bottomRight.X + margin ||
                    y < topLeft.Y - margin || y > bottomRight.Y + margin)
                {
                    handled = true;
                    return new IntPtr(HtTransparent);
                }
            }
            catch
            {
                // Si la ventana aún no está lista, dejamos el comportamiento normal.
            }
        }

        return IntPtr.Zero;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.IsExpanded) or nameof(MainViewModel.IsHidden))
        {
            if (_viewModel.IsHidden)
            {
                Hide();
                return;
            }

            if (!IsVisible)
            {
                Show();
            }

            ApplyIslandSize(animate: true);
            RepositionToMonitor();
        }
    }

    private void ApplyIslandSize(bool animate)
    {
        var targetWidth = _viewModel.IsExpanded ? ExpandedWidth : CollapsedWidth;
        var targetHeight = _viewModel.IsExpanded ? ExpandedHeight : CollapsedHeight;
        var animateNow = animate && _settings.Settings.AnimationsEnabled && IsLoaded;
        var duration = animateNow ? TimeSpan.FromMilliseconds(240) : TimeSpan.Zero;
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };

        Island.BeginAnimation(WidthProperty, null);
        Island.BeginAnimation(HeightProperty, null);

        var fromWidth = Island.ActualWidth > 0 ? Island.ActualWidth : CollapsedWidth;
        var fromHeight = Island.ActualHeight > 0 ? Island.ActualHeight : CollapsedHeight;

        Island.Width = targetWidth;
        Island.Height = targetHeight;
        Island.CornerRadius = new CornerRadius(_viewModel.IsExpanded ? 26 : 29);

        if (!animateNow || Math.Abs(fromWidth - targetWidth) < 0.5 && Math.Abs(fromHeight - targetHeight) < 0.5)
        {
            return;
        }

        Island.BeginAnimation(WidthProperty, new DoubleAnimation(fromWidth, targetWidth, duration)
        {
            EasingFunction = easing,
            FillBehavior = FillBehavior.Stop
        });
        Island.BeginAnimation(HeightProperty, new DoubleAnimation(fromHeight, targetHeight, duration)
        {
            EasingFunction = easing,
            FillBehavior = FillBehavior.Stop
        });
    }

    public void RepositionToMonitor()
    {
        if (_hwnd == IntPtr.Zero)
        {
            return;
        }

        try
        {
            var screen = MonitorService.Resolve(_settings.Settings.MonitorDeviceName);
            var bounds = screen.Bounds;
            if (!NativeMethods.GetWindowRect(_hwnd, out var rect))
            {
                return;
            }

            var width = Math.Max(1, rect.Width);
            var x = bounds.Left + (bounds.Width - width) / 2;
            var y = bounds.Top + 6;
            NativeMethods.SetWindowPos(
                _hwnd,
                NativeMethods.HWND_TOPMOST,
                x,
                y,
                0,
                0,
                NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo posicionar la isla: {ex.Message}");
        }
    }

    public void ShowIsland()
    {
        _viewModel.SetHidden(false);
        if (!IsVisible)
        {
            Show();
        }

        Topmost = true;
        RepositionToMonitor();
        Activate();
    }

    public void ToggleIsland()
    {
        if (!IsVisible || _viewModel.IsHidden)
        {
            ShowIsland();
            return;
        }

        _viewModel.ToggleIsland();
    }

    public void SetIslandVisible(bool visible)
    {
        if (visible)
        {
            if (_viewModel.IsHidden)
            {
                ShowIsland();
            }
        }
        else
        {
            _viewModel.SetHidden(true);
            Hide();
        }
    }

    private void CollapsedView_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (FindButton(e.OriginalSource as DependencyObject) is not null)
        {
            return;
        }

        _viewModel.IsExpanded = true;
    }

    private static ButtonBase? FindButton(DependencyObject? source)
    {
        while (source is not null)
        {
            if (source is ButtonBase button)
            {
                return button;
            }

            source = System.Windows.Media.VisualTreeHelper.GetParent(source);
        }

        return null;
    }

    private void HideButton_Click(object sender, RoutedEventArgs e)
    {
        SetIslandVisible(false);
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _viewModel.IsExpanded)
        {
            _viewModel.IsExpanded = false;
            e.Handled = true;
        }
        else if (e.Key == Key.W && Keyboard.Modifiers == ModifierKeys.Control)
        {
            SetIslandVisible(false);
            e.Handled = true;
        }
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (!AllowClose)
        {
            e.Cancel = true;
            if (!_closingToTray)
            {
                _closingToTray = true;
                SetIslandVisible(false);
                _closingToTray = false;
            }
        }
        else
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }
    }
}
