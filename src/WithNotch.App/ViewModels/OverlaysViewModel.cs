using System.Windows.Media;
using WithNotch.Core;
using WithNotch.Core.Models;
using WithNotch.Infrastructure;
using WithNotch.Views;

namespace WithNotch.ViewModels;

public sealed record CrosshairColorOption(string Hex, Brush Brush);

/// <summary>Estado de los overlays de juego y accesibilidad.</summary>
public sealed class OverlaysViewModel : ObservableObject
{
    private readonly SettingsStore _settings;
    private GameOverlayWindow? _gameWindow;
    private SpotlightWindow? _spotlightWindow;

    private bool _gameEnabled;
    private bool _crosshairEnabled;
    private string _crosshairColor;
    private int _crosshairSize;
    private int _crosshairGap;
    private int _crosshairThickness;
    private bool _hudEnabled;
    private bool _spotlightEnabled;
    private int _spotlightRadius;
    private double _spotlightDim;
    private bool _spotlightRing;

    public OverlaysViewModel(SettingsStore settings)
    {
        _settings = settings;
        var value = settings.Settings;
        _gameEnabled = value.GameOverlayEnabled;
        _crosshairEnabled = value.CrosshairEnabled;
        _crosshairColor = value.CrosshairColor;
        _crosshairSize = value.CrosshairSize;
        _crosshairGap = value.CrosshairGap;
        _crosshairThickness = value.CrosshairThickness;
        _hudEnabled = value.OverlayHudEnabled;
        _spotlightEnabled = value.SpotlightEnabled;
        _spotlightRadius = value.SpotlightRadius;
        _spotlightDim = value.SpotlightDim;
        _spotlightRing = value.SpotlightRing;

        CrosshairColors = new[]
        {
            new CrosshairColorOption("#8CF7C6", Frozen("#8CF7C6")),
            new CrosshairColorOption("#FFFFFF", Frozen("#FFFFFF")),
            new CrosshairColorOption("#4ADE80", Frozen("#4ADE80")),
            new CrosshairColorOption("#22D3EE", Frozen("#22D3EE")),
            new CrosshairColorOption("#F472B6", Frozen("#F472B6")),
            new CrosshairColorOption("#FACC15", Frozen("#FACC15")),
            new CrosshairColorOption("#EF4444", Frozen("#EF4444"))
        };

        ToggleGameCommand = new RelayCommand(() => GameEnabled = !GameEnabled);
        ToggleSpotlightCommand = new RelayCommand(() => SpotlightEnabled = !SpotlightEnabled);
        SetCrosshairColorCommand = new RelayCommand(parameter =>
        {
            if (parameter is CrosshairColorOption option)
            {
                CrosshairColor = option.Hex;
            }
            else if (parameter is string hex)
            {
                CrosshairColor = hex;
            }
        });
        ResetCrosshairCommand = new RelayCommand(() =>
        {
            CrosshairEnabled = true;
            CrosshairSize = 12;
            CrosshairGap = 5;
            CrosshairThickness = 2;
            CrosshairColor = "#8CF7C6";
        });
    }

    public IReadOnlyList<CrosshairColorOption> CrosshairColors { get; }
    public RelayCommand ToggleGameCommand { get; }
    public RelayCommand ToggleSpotlightCommand { get; }
    public RelayCommand SetCrosshairColorCommand { get; }
    public RelayCommand ResetCrosshairCommand { get; }

    public void Attach(GameOverlayWindow gameWindow, SpotlightWindow spotlightWindow)
    {
        _gameWindow = gameWindow;
        _spotlightWindow = spotlightWindow;
        _gameWindow.SetEnabled(GameEnabled);
        _spotlightWindow.SetEnabled(SpotlightEnabled);
    }

    public bool GameEnabled
    {
        get => _gameEnabled;
        set
        {
            if (!SetProperty(ref _gameEnabled, value))
            {
                return;
            }

            _settings.Settings.GameOverlayEnabled = value;
            _settings.ScheduleSave();
            _gameWindow?.SetEnabled(value);
            OnPropertyChanged(nameof(GameStatusText), nameof(GameToggleText));
        }
    }

    public string GameStatusText => GameEnabled ? "Overlay visible" : "Overlay oculto";

    public string GameToggleText => GameEnabled ? "Ocultar overlay" : "Mostrar overlay";

    public bool CrosshairEnabled
    {
        get => _crosshairEnabled;
        set
        {
            if (SetProperty(ref _crosshairEnabled, value))
            {
                _settings.Settings.CrosshairEnabled = value;
                _settings.ScheduleSave();
            }
        }
    }

    public string CrosshairColor
    {
        get => _crosshairColor;
        set
        {
            if (SetProperty(ref _crosshairColor, value))
            {
                _settings.Settings.CrosshairColor = value;
                _settings.ScheduleSave();
                OnPropertyChanged(nameof(CrosshairBrush));
            }
        }
    }

    public Brush CrosshairBrush => Frozen(CrosshairColor);

    public int CrosshairSize
    {
        get => _crosshairSize;
        set
        {
            if (SetProperty(ref _crosshairSize, Math.Clamp(value, 4, 40)))
            {
                _settings.Settings.CrosshairSize = _crosshairSize;
                _settings.ScheduleSave();
            }
        }
    }

    public int CrosshairGap
    {
        get => _crosshairGap;
        set
        {
            if (SetProperty(ref _crosshairGap, Math.Clamp(value, 0, 20)))
            {
                _settings.Settings.CrosshairGap = _crosshairGap;
                _settings.ScheduleSave();
            }
        }
    }

    public int CrosshairThickness
    {
        get => _crosshairThickness;
        set
        {
            if (SetProperty(ref _crosshairThickness, Math.Clamp(value, 1, 6)))
            {
                _settings.Settings.CrosshairThickness = _crosshairThickness;
                _settings.ScheduleSave();
            }
        }
    }

    public bool HudEnabled
    {
        get => _hudEnabled;
        set
        {
            if (SetProperty(ref _hudEnabled, value))
            {
                _settings.Settings.OverlayHudEnabled = value;
                _settings.ScheduleSave();
            }
        }
    }

    public bool SpotlightEnabled
    {
        get => _spotlightEnabled;
        set
        {
            if (!SetProperty(ref _spotlightEnabled, value))
            {
                return;
            }

            _settings.Settings.SpotlightEnabled = value;
            _settings.ScheduleSave();
            _spotlightWindow?.SetEnabled(value);
            OnPropertyChanged(nameof(SpotlightStatusText), nameof(SpotlightToggleText));
        }
    }

    public string SpotlightStatusText => SpotlightEnabled ? "Foco activo" : "Foco desactivado";

    public string SpotlightToggleText => SpotlightEnabled ? "Desactivar foco" : "Activar foco";

    public int SpotlightRadius
    {
        get => _spotlightRadius;
        set
        {
            if (SetProperty(ref _spotlightRadius, Math.Clamp(value, 80, 600)))
            {
                _settings.Settings.SpotlightRadius = _spotlightRadius;
                _settings.ScheduleSave();
            }
        }
    }

    public double SpotlightDim
    {
        get => _spotlightDim;
        set
        {
            if (SetProperty(ref _spotlightDim, Math.Clamp(value, 0.1, 0.85)))
            {
                _settings.Settings.SpotlightDim = _spotlightDim;
                _settings.ScheduleSave();
            }
        }
    }

    public bool SpotlightRing
    {
        get => _spotlightRing;
        set
        {
            if (SetProperty(ref _spotlightRing, value))
            {
                _settings.Settings.SpotlightRing = value;
                _settings.ScheduleSave();
            }
        }
    }

    private static Brush Frozen(string hex)
    {
        try
        {
            var color = (Color)ColorConverter.ConvertFromString(hex);
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }
        catch
        {
            return Brushes.White;
        }
    }
}
