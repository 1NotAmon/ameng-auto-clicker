using System.Windows;

namespace AmonClicker;

public partial class StartupWindow : Window
{
    private double _progress;

    public StartupWindow()
    {
        InitializeComponent();
        SetStatus("Starting up…", 5);
    }

    public void SetStatus(string message, double progress)
    {
        StatusText.Text = message;
        _progress = Math.Clamp(progress, 0, 100);
        UpdateProgressWidth();
    }

    private void ProgressTrack_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateProgressWidth();

    private void UpdateProgressWidth()
    {
        if (ProgressTrack.ActualWidth <= 0) return;
        ProgressFill.Width = Math.Max(8, ProgressTrack.ActualWidth * _progress / 100.0);
    }
}
