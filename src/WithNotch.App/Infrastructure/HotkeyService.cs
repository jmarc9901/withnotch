namespace WithNotch.Infrastructure;

public enum HotkeyAction
{
    ToggleIsland,
    NewNote,
    Timers,
    Pomodoro,
    GameOverlay,
    Spotlight
}

public sealed record HotkeyBinding(HotkeyAction Action, string Keys, string Description);

/// <summary>Atajos globales con RegisterHotKey.</summary>
public sealed class HotkeyService : IDisposable
{
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModNoRepeat = 0x4000;
    private IntPtr _hwnd;
    private readonly List<int> _registered = new();

    private static readonly (int Id, HotkeyAction Action, string Keys, string Description, uint VirtualKey)[] Definitions =
    {
        (1, HotkeyAction.ToggleIsland, "Ctrl + Alt + Espacio", "Abrir o cerrar la isla", 0x20),
        (2, HotkeyAction.NewNote, "Ctrl + Alt + N", "Nueva nota flotante", 0x4E),
        (3, HotkeyAction.Timers, "Ctrl + Alt + T", "Temporizadores", 0x54),
        (4, HotkeyAction.Pomodoro, "Ctrl + Alt + P", "Iniciar o pausar Pomodoro", 0x50),
        (5, HotkeyAction.GameOverlay, "Ctrl + Alt + G", "Overlay de juego", 0x47),
        (6, HotkeyAction.Spotlight, "Ctrl + Alt + A", "Foco accesible", 0x41)
    };

    public static IReadOnlyList<HotkeyBinding> Bindings { get; } = Definitions
        .Select(definition => new HotkeyBinding(definition.Action, definition.Keys, definition.Description))
        .ToList();

    public event EventHandler<HotkeyAction>? Pressed;

    public IReadOnlyList<HotkeyBinding> RegisterAll(IntPtr hwnd)
    {
        _hwnd = hwnd;
        var failed = new List<HotkeyBinding>();
        foreach (var definition in Definitions)
        {
            if (NativeMethods.RegisterHotKey(_hwnd, definition.Id, ModControl | ModAlt | ModNoRepeat, definition.VirtualKey))
            {
                _registered.Add(definition.Id);
            }
            else
            {
                failed.Add(new HotkeyBinding(definition.Action, definition.Keys, definition.Description));
                Logger.Warn($"No se pudo registrar el atajo {definition.Keys}.");
            }
        }

        return failed;
    }

    public bool HandleMessage(int msg, IntPtr wParam)
    {
        if (msg != NativeMethods.WM_HOTKEY)
        {
            return false;
        }

        var id = wParam.ToInt32();
        foreach (var definition in Definitions)
        {
            if (definition.Id == id)
            {
                Pressed?.Invoke(this, definition.Action);
                return true;
            }
        }

        return false;
    }

    public void Dispose()
    {
        foreach (var id in _registered)
        {
            NativeMethods.UnregisterHotKey(_hwnd, id);
        }

        _registered.Clear();
    }
}
