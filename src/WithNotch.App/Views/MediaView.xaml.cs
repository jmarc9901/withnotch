using System.Windows.Controls;
using System.Windows.Input;
using WithNotch.ViewModels;

namespace WithNotch.Views;

public partial class MediaView : UserControl
{
    public MediaView()
    {
        InitializeComponent();
    }

    private void Seek_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is MediaViewModel { HasMedia: true } viewModel)
        {
            viewModel.BeginSeek();
        }
    }

    private void Seek_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is MediaViewModel { HasMedia: true } viewModel)
        {
            _ = viewModel.CommitSeekAsync(SeekSlider.Value);
        }
    }
}
