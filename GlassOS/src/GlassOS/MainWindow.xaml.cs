using System.Windows;
using GlassOS.Core.Services;

namespace GlassOS;

public partial class MainWindow : Window
{
    private readonly WindowsAppearanceService _appearance = new();
    private readonly BackupService _backups = new();

    public MainWindow()
    {
        InitializeComponent();
    }

    private void Backup_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var path = _backups.Save(_appearance.Capture());
            StatusText.Text = $"Backup saved: {path}";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Backup failed: {ex.Message}";
        }
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _appearance.Apply(DarkModeCheck.IsChecked == true, TransparencyCheck.IsChecked == true);
            StatusText.Text = "Windows appearance settings applied. Some shell elements may need a sign-out to refresh.";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Could not apply settings: {ex.Message}";
        }
    }

    private void Restore_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var latest = _backups.ListBackups().FirstOrDefault();
            if (latest is null)
            {
                StatusText.Text = "No GlassOS backups found.";
                return;
            }

            var snapshot = _backups.Load<WindowsAppearanceService.AppearanceSnapshot>(latest);
            if (snapshot is null)
            {
                StatusText.Text = "The selected backup could not be read.";
                return;
            }

            _appearance.Restore(snapshot);
            StatusText.Text = $"Restored settings from {Path.GetFileName(latest)}.";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Restore failed: {ex.Message}";
        }
    }
}
