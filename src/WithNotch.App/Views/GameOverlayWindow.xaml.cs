using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using WithNotch.Infrastructure;
using WithNotch.ViewModels;
using Forms = System.Windows.Forms;

namespace WithNotch.Views;

/// <summary>Overlay ligero de juego: mira vectorial y HUD, sin capturar el ratón.</summary>
public partial class GameOverlayWindow : Window
{
    private readonly DispatcherTimer _clock;
    private IntPtr _hwnd;
    private bool _enabled;

    public GameOverlayWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        _clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clock.Tick += (_, _) => UpdateClock();
        SourceInitialized += OnSourceInitialized;
        UpdateClock();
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
            _clock.Start();
            UpdateClock();
        }
        else
        {
            _clock.Stop();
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

    private void Reposition()
    {
        if (_hwnd == IntPtr.Zero)
        {
            return;
        }

        try
        {
            var bounds = Forms.Screen.PrimaryScreen?.Bounds ?? Forms.SystemInformation.VirtualScreen;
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
            Logger.Warn($"No se pudo posicionar el overlay: {ex.Message}");
        }
    }

    private void UpdateClock()
    {
        HudClock.Text = DateTime.Now.ToString("HH:mm");
    }
}
