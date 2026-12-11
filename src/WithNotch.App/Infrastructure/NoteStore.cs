using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Threading;
using WithNotch.Core.Models;

namespace WithNotch.Infrastructure;

/// <summary>Notas autosave con escritura atómica.</summary>
public sealed class NoteStore : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly DispatcherTimer _saveTimer;
    private bool _dirty;

    public NoteStore()
    {
        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(750) };
        _saveTimer.Tick += (_, _) =>
        {
            _saveTimer.Stop();
            SaveNow();
        };
    }

    public ObservableCollection<Note> Notes { get; } = new();

    public void Load(bool createWelcomeNote)
    {
        AppPaths.EnsureCreated();
        try
        {
            if (File.Exists(AppPaths.NotesFile))
            {
                var json = File.ReadAllText(AppPaths.NotesFile);
                var notes = JsonSerializer.Deserialize<List<Note>>(json, JsonOptions) ?? new List<Note>();
                foreach (var note in notes)
                {
                    note.IsFloating = false;
                    Attach(note);
                    Notes.Add(note);
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Error("No se pudieron cargar las notas.", ex);
        }

        if (Notes.Count == 0 && createWelcomeNote)
        {
            var welcome = new Note
            {
                Title = "Bienvenido a WithNotch",
                Color = NoteColor.Aurora,
                Content = "Tu isla dinámica para Windows.\n\n" +
                          "• Ctrl + Alt + Espacio abre y cierra la isla.\n" +
                          "• Ctrl + Alt + N crea una nota al instante.\n" +
                          "• Arrastra esta ventana flotante a donde quieras.\n" +
                          "• Todo se guarda solo, sin nubes y sin cuentas.\n\n" +
                          "Pulsa «Flotar» para tenerla siempre a mano."
            };

            var downloads = new Note
            {
                Title = "Atajos de WithNotch",
                Color = NoteColor.Mint,
                Content = "Ctrl + Alt + Espacio   Isla\n" +
                          "Ctrl + Alt + N         Nueva nota\n" +
                          "Ctrl + Alt + T         Temporizadores\n" +
                          "Ctrl + Alt + P         Pomodoro\n" +
                          "Ctrl + Alt + G         Overlay de juego\n" +
                          "Ctrl + Alt + A         Foco accesible"
            };

            Attach(welcome);
            Notes.Add(welcome);
            Attach(downloads);
            Notes.Add(downloads);
        }

        if (Notes.Count > 0)
        {
            ScheduleSave();
        }
    }

    public Note Create(string? title = null, string? content = null, NoteColor color = NoteColor.Aurora)
    {
        var note = new Note
        {
            Title = title ?? "Nueva nota",
            Content = content ?? string.Empty,
            Color = color
        };

        Attach(note);
        Notes.Insert(0, note);
        ScheduleSave();
        return note;
    }

    public void Delete(Note note)
    {
        note.PropertyChanged -= OnNoteChanged;
        Notes.Remove(note);
        ScheduleSave();
    }

    public void ScheduleSave()
    {
        _dirty = true;
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    public void SaveNow()
    {
        if (!_dirty)
        {
            return;
        }

        _dirty = false;
        try
        {
            var snapshot = Notes.Select(note => new Note
            {
                Id = note.Id,
                Title = note.Title,
                Content = note.Content,
                Color = note.Color,
                CreatedAt = note.CreatedAt,
                UpdatedAt = note.UpdatedAt,
                IsFloating = note.IsFloating,
                X = note.X,
                Y = note.Y
            }).ToList();

            var json = JsonSerializer.Serialize(snapshot, JsonOptions);
            var temp = AppPaths.NotesFile + ".tmp";
            File.WriteAllText(temp, json);
            File.Move(temp, AppPaths.NotesFile, true);
        }
        catch (Exception ex)
        {
            Logger.Error("No se pudieron guardar las notas.", ex);
        }
    }

    public void Flush()
    {
        _saveTimer.Stop();
        SaveNow();
    }

    public void Dispose()
    {
        _saveTimer.Stop();
        SaveNow();
    }

    private void Attach(Note note) => note.PropertyChanged += OnNoteChanged;

    private void OnNoteChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(Note.Title) or nameof(Note.Content) or nameof(Note.Color)
            or nameof(Note.IsFloating) or nameof(Note.X) or nameof(Note.Y) or nameof(Note.UpdatedAt))
        {
            ScheduleSave();
        }
    }
}
