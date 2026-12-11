using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using WithNotch.Core.Models;

namespace WithNotch.Views;

/// <summary>Nota flotante siempre visible, arrastrable y con autoguardado.</summary>
public partial class NoteWindow : Window
{
    private bool _ready;

    public NoteWindow(Note note)
    {
        Model = note;
        Colors = Enum.GetValues<NoteColor>();
        InitializeComponent();
        DataContext = this;

        Loaded += (_, _) =>
        {
            _ready = true;
            Model.X = Left;
            Model.Y = Top;
        };

        LocationChanged += (_, _) =>
        {
            if (!_ready)
            {
                return;
            }

            Model.X = Left;
            Model.Y = Top;
        };

        Closed += (_, _) => Model.IsFloating = false;
    }

    public Note Model { get; }
    public IReadOnlyList<NoteColor> Colors { get; }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState != MouseButtonState.Pressed)
        {
            return;
        }

        if (FindInteractive(e.OriginalSource as DependencyObject) is not null)
        {
            return;
        }

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // El botón ya se soltó.
        }
    }

    private static DependencyObject? FindInteractive(DependencyObject? source)
    {
        while (source is not null)
        {
            if (source is ButtonBase or TextBox)
            {
                return source;
            }

            source = System.Windows.Media.VisualTreeHelper.GetParent(source);
        }

        return null;
    }

    private void Color_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: NoteColor color })
        {
            Model.Color = color;
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
