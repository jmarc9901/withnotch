namespace WithNotch.Core.Models;

/// <summary>Preferencias persistidas de WithNotch. Los valores se normalizan al cargar.</summary>
public sealed class AppSettings
{
    public const int CurrentSchemaVersion = 2;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    // Aspecto
    public string Accent { get; set; } = "Aurora";
    public double GlassOpacity { get; set; } = 0.97;
    public bool AnimationsEnabled { get; set; } = true;
    public bool AutoHideFullscreen { get; set; } = true;
    public bool StartWithWindows { get; set; }
    public string MonitorDeviceName { get; set; } = string.Empty;

    // Sistema
    public bool SystemToasts { get; set; }

    // API local
    public bool ApiEnabled { get; set; } = true;
    public int ApiPort { get; set; } = 43110;
    public string? ApiToken { get; set; }

    // Overlay de juego
    public bool GameOverlayEnabled { get; set; }
    public bool CrosshairEnabled { get; set; } = true;
    public string CrosshairColor { get; set; } = "#8CF7C6";
    public int CrosshairSize { get; set; } = 12;
    public int CrosshairGap { get; set; } = 5;
    public int CrosshairThickness { get; set; } = 2;
    public bool OverlayHudEnabled { get; set; } = true;

    // Overlay de accesibilidad (foco)
    public bool SpotlightEnabled { get; set; }
    public int SpotlightRadius { get; set; } = 180;
    public double SpotlightDim { get; set; } = 0.55;
    public bool SpotlightRing { get; set; } = true;

    // Pomodoro
    public int PomodoroFocusMinutes { get; set; } = 25;
    public int PomodoroBreakMinutes { get; set; } = 5;
    public int PomodoroLongBreakMinutes { get; set; } = 15;
    public int PomodoroSessionsBeforeLongBreak { get; set; } = 4;
    public bool PomodoroAutoStartNext { get; set; }

    // Portapapeles
    public bool ClipboardCapture { get; set; } = true;
    public bool ClipboardPersistPinned { get; set; } = true;
    public int ClipboardLimit { get; set; } = 30;

    // Comportamiento
    public bool StartExpanded { get; set; }
    public bool IsFirstRun { get; set; } = true;

    public void Normalize()
    {
        SchemaVersion = CurrentSchemaVersion;
        Accent = string.IsNullOrWhiteSpace(Accent) ? "Aurora" : Accent.Trim();
        GlassOpacity = Math.Clamp(GlassOpacity, 0.55, 0.99);
        MonitorDeviceName ??= string.Empty;
        ApiPort = Math.Clamp(ApiPort, 1024, 65535);
        ApiToken = string.IsNullOrWhiteSpace(ApiToken) ? null : ApiToken!.Trim();
        CrosshairSize = Math.Clamp(CrosshairSize, 4, 40);
        CrosshairGap = Math.Clamp(CrosshairGap, 0, 20);
        CrosshairThickness = Math.Clamp(CrosshairThickness, 1, 6);
        CrosshairColor = string.IsNullOrWhiteSpace(CrosshairColor) ? "#8CF7C6" : CrosshairColor.Trim();
        SpotlightRadius = Math.Clamp(SpotlightRadius, 80, 600);
        SpotlightDim = Math.Clamp(SpotlightDim, 0.1, 0.85);
        PomodoroFocusMinutes = Math.Clamp(PomodoroFocusMinutes, 1, 180);
        PomodoroBreakMinutes = Math.Clamp(PomodoroBreakMinutes, 1, 60);
        PomodoroLongBreakMinutes = Math.Clamp(PomodoroLongBreakMinutes, 1, 120);
        PomodoroSessionsBeforeLongBreak = Math.Clamp(PomodoroSessionsBeforeLongBreak, 2, 12);
        ClipboardLimit = Math.Clamp(ClipboardLimit, 5, 200);
    }

    public AppSettings Clone() => (AppSettings)MemberwiseClone();
}
