using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace AmonClicker;

public partial class FluentDialogWindow : Window
{
    public MessageBoxResult Result { get; private set; } = MessageBoxResult.None;

    public FluentDialogWindow(Window? owner, string message, string caption, MessageBoxButton buttons, MessageBoxImage image)
    {
        InitializeComponent();
        Title = caption;
        DialogMessage.Text = message;
        DialogGlyph.Text = image switch
        {
            MessageBoxImage.Warning => "!",
            MessageBoxImage.Question => "?",
            MessageBoxImage.Error => "×",
            _ => "i"
        };
        if (buttons == MessageBoxButton.YesNo)
        {
            YesNoButtons.Visibility = Visibility.Visible;
            OkButton.Visibility = Visibility.Collapsed;
        }
        if (owner is not null)
        {
            Owner = owner;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        else
        {
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        MotionWindow.Attach(this, MotionTiming.Dialog);
        SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(this).Handle;
            var brush = Application.Current.Resources["WindowBackgroundBrush"] as SolidColorBrush;
            NativeMethods.ApplyWindowTheme(handle, brush?.Color.R < 100);
        };
        Loaded += (_, _) =>
        {
            if (buttons == MessageBoxButton.YesNo) YesNoButtons.Children.OfType<FrameworkElement>().LastOrDefault()?.Focus();
            else OkButton.Focus();
        };
    }

    private void YesButton_Click(object sender, RoutedEventArgs e)
    {
        Result = MessageBoxResult.Yes;
        Close();
    }

    private void NoButton_Click(object sender, RoutedEventArgs e)
    {
        Result = MessageBoxResult.No;
        Close();
    }

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        Result = MessageBoxResult.OK;
        Close();
    }
}

internal static class FluentDialog
{
    public static MessageBoxResult Show(Window? owner, string message, string caption, MessageBoxButton buttons, MessageBoxImage image)
    {
        var dialog = new FluentDialogWindow(owner, message, caption, buttons, image);
        dialog.ShowDialog();
        return dialog.Result;
    }
}
