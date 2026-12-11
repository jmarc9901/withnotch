using System.Collections.ObjectModel;
using System.Windows;
using WithNotch.Core;
using WithNotch.Core.Models;
using WithNotch.Infrastructure;
using WithNotch.Views;

namespace WithNotch.ViewModels;

public sealed class NotesViewModel : ObservableObject
{
    private readonly NoteStore _store;
    private readonly NoteWindowManager _windows;
    private Note? _selectedNote;

    public NotesViewModel(NoteStore store, NoteWindowManager windows)
    {
        _store = store;
        _windows = windows;
        Notes = store.Notes;
        Notes.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasNotes), nameof(CountText));
            if (SelectedNote is null || !Notes.Contains(SelectedNote))
            {
                SelectedNote = Notes.FirstOrDefault();
            }
        };

        NewNoteCommand = new RelayCommand(() => NewNote());
        DeleteNoteCommand = new RelayCommand(DeleteSelected, () => SelectedNote is not null);
        PopOutCommand = new RelayCommand(PopOutSelected, () => SelectedNote is not null);
        SetColorCommand = new RelayCommand(parameter => SetColor(parameter));
        SelectedNote = Notes.FirstOrDefault();
    }

    public ObservableCollection<Note> Notes { get; }
    public IReadOnlyList<NoteColor> Colors { get; } = Enum.GetValues<NoteColor>();

    public RelayCommand NewNoteCommand { get; }
    public RelayCommand DeleteNoteCommand { get; }
    public RelayCommand PopOutCommand { get; }
    public RelayCommand SetColorCommand { get; }

    public Note? SelectedNote
    {
        get => _selectedNote;
        set
        {
            if (!SetProperty(ref _selectedNote, value))
            {
                return;
            }

            OnPropertyChanged(nameof(HasSelection));
            DeleteNoteCommand.RaiseCanExecuteChanged();
            PopOutCommand.RaiseCanExecuteChanged();
        }
    }

    public bool HasNotes => Notes.Count > 0;
    public bool HasSelection => SelectedNote is not null;

    public string CountText => Notes.Count == 1 ? "1 nota" : $"{Notes.Count} notas";

    public void NewNote()
    {
        var note = _store.Create();
        SelectedNote = note;
    }

    public void DeleteSelected()
    {
        var note = SelectedNote;
        if (note is null)
        {
            return;
        }

        _windows.Close(note);
        _store.Delete(note);
        SelectedNote = Notes.FirstOrDefault();
    }

    public void PopOutSelected()
    {
        if (SelectedNote is { } note)
        {
            _windows.Open(note);
        }
    }

    private void SetColor(object? parameter)
    {
        if (SelectedNote is null)
        {
            return;
        }

        if (parameter is NoteColor color)
        {
            SelectedNote.Color = color;
            return;
        }

        if (parameter is string text && Enum.TryParse<NoteColor>(text, ignoreCase: true, out var parsed))
        {
            SelectedNote.Color = parsed;
        }
    }
}

public sealed class NoteWindowManager : IDisposable
{
    private readonly NoteStore _store;
    private readonly Dictionary<string, NoteWindow> _windows = new(StringComparer.OrdinalIgnoreCase);
    private int _cascade;

    public NoteWindowManager(NoteStore store)
    {
        _store = store;
    }

    public void Dispose()
    {
        CloseAll();
    }

    public void RestoreFloating()
    {
        foreach (var note in _store.Notes.Where(note => note.IsFloating).ToList())
        {
            Open(note);
        }
    }

    public void Open(Note note)
    {
        if (_windows.TryGetValue(note.Id, out var existing))
        {
            if (existing.WindowState == WindowState.Minimized)
            {
                existing.WindowState = WindowState.Normal;
            }

            existing.Activate();
            return;
        }

        var window = new NoteWindow(note);
        window.Closed += (_, _) =>
        {
            _windows.Remove(note.Id);
            note.IsFloating = false;
        };

        Position(window, note);
        _windows[note.Id] = window;
        note.IsFloating = true;
        window.Show();
        window.Activate();
        _store.ScheduleSave();
    }

    private void Position(Window window, Note note)
    {
        var area = SystemParameters.WorkArea;
        if (note.X > 0 && note.Y > 0 && note.X < area.Right - 80 && note.Y < area.Bottom - 80)
        {
            window.Left = note.X;
            window.Top = note.Y;
            return;
        }

        var offset = (_cascade++ % 6) * 26;
        window.Left = Math.Max(area.Left + 24, area.Right - window.Width - 32 - offset);
        window.Top = Math.Max(area.Top + 80, area.Top + 110 + offset);
        note.X = window.Left;
        note.Y = window.Top;
    }

    public void Close(Note note)
    {
        if (_windows.TryGetValue(note.Id, out var window))
        {
            window.Close();
        }
    }

    public void CloseAll()
    {
        foreach (var window in _windows.Values.ToList())
        {
            window.Close();
        }

        _windows.Clear();
    }
}
