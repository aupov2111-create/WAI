using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GlassOS.Core.Services;
using GlassOS.Core.Integrations;
using GlassOS.Core.Themes;

namespace GlassOS;

public partial class MainWindow : Window
{
    private readonly WindowsAppearanceService _appearance = new();
    private readonly BackupService _backups = new();
    private readonly ThemeProfileStore _profiles = new();
    private readonly WindowsEnvironmentService _environment = new();
    private readonly IntegrationCompatibilityService _integrationCompatibility = new();
    private readonly InstallPlanFactory _installPlans = new();
    private readonly ExplorerBlurMicaReleaseService _explorerRelease = new();
    private VerifiedReleaseAsset? _verifiedExplorerAsset;
    private string? _stagedExplorerArchivePath;
    private readonly ExplorerBlurMicaArchiveService _explorerArchive = new();
    private readonly TranslucentTbReleaseService _translucentTbRelease = new();
    private VerifiedReleaseAsset? _verifiedTranslucentTbAsset;
    private readonly ResourceUsageService _resourceUsage = new();

    public MainWindow()
    {
        InitializeComponent();
        ApplyPerformanceMode("Balanced");
        LoadCurrentWindowsSettings();
        ApplyPreviewTheme("Graphite Glass");
        RefreshSystemInfo();
    }

    private const int DwmwaSystemBackdropType = 38;
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaWindowCornerPreference = 33;

    private enum SystemBackdropType
    {
        None = 1,
        MainWindow = 2,
        TransientWindow = 3
    }

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd, int attribute, ref int attributeValue, int attributeSize);

    private void Window_SourceInitialized(object? sender, EventArgs e)
    {
        if (WindowBackdropCombo is not null)
        {
            var selectedMaterial = (WindowBackdropCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "mica";
            ApplyWindowBackdrop(selectedMaterial);
        }
    }

    private void ApplyWindowBackdrop_Click(object sender, RoutedEventArgs e)
    {
        var tag = (WindowBackdropCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "mica";
        ApplyWindowBackdrop(tag);
    }

    private void ApplyWindowBackdrop(string material)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621))
        {
            Background = new SolidColorBrush(Color.FromRgb(17, 21, 27));
            BackdropStatusText.Text = "Native system backdrops require Windows 11 22H2 (build 22621) or later. GlassOS is using its opaque graphite fallback.";
            return;
        }

        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero)
        {
            Background = new SolidColorBrush(Color.FromRgb(17, 21, 27));
            BackdropStatusText.Text = "The native window handle is not ready yet. GlassOS is using its opaque graphite fallback.";
            return;
        }

        var backdrop = material switch
        {
            "acrylic" => (int)SystemBackdropType.TransientWindow,
            "none" => (int)SystemBackdropType.None,
            _ => (int)SystemBackdropType.MainWindow
        };
        int result;
        try
        {
            result = DwmSetWindowAttribute(hwnd, DwmwaSystemBackdropType, ref backdrop, sizeof(int));
        }
        catch (DllNotFoundException)
        {
            Background = new SolidColorBrush(Color.FromRgb(17, 21, 27));
            BackdropStatusText.Text = "The Windows DWM API is unavailable. GlassOS is using its opaque graphite fallback.";
            return;
        }
        catch (EntryPointNotFoundException)
        {
            Background = new SolidColorBrush(Color.FromRgb(17, 21, 27));
            BackdropStatusText.Text = "This Windows build does not expose the requested DWM API. GlassOS is using its opaque graphite fallback.";
            return;
        }

        if (result < 0)
        {
            Background = new SolidColorBrush(Color.FromRgb(17, 21, 27));
            BackdropStatusText.Text = $"Windows rejected the requested material (HRESULT 0x{result:X8}). GlassOS is using its opaque graphite fallback.";
            return;
        }

        Background = material == "none"
            ? new SolidColorBrush(Color.FromRgb(17, 21, 27))
            : Brushes.Transparent;

        try
        {
            var darkMode = 1;
            _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref darkMode, sizeof(int));
            var roundedCorners = 2;
            _ = DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref roundedCorners, sizeof(int));
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            // The backdrop request succeeded; title-bar refinements are optional.
        }

        BackdropStatusText.Text = material switch
        {
            "acrylic" => "Desktop Acrylic requested from DWM for the GlassOS window. Windows may fall back based on power, contrast and system policy.",
            "none" => "Native DWM backdrop disabled for the GlassOS window.",
            _ => "Mica requested from DWM for the GlassOS window. Windows controls rendering and may fall back based on system policy."
        };
    }

    private void LoadCurrentWindowsSettings()
    {
        try
        {
            var current = _appearance.Capture();
            if (current.AppsUseLightTheme.HasValue)
                DarkModeCheck.IsChecked = current.AppsUseLightTheme.Value == 0;
            if (current.EnableTransparency.HasValue)
                TransparencyCheck.IsChecked = current.EnableTransparency.Value != 0;
            if (current.ColorPrevalence.HasValue)
                TaskbarAccentCheck.IsChecked = current.ColorPrevalence.Value != 0;
            if (current.TaskbarAl.HasValue)
            {
                var tag = current.TaskbarAl.Value == 0 ? "left" : "center";
                TaskbarAlignmentCombo.SelectedItem = TaskbarAlignmentCombo.Items.Cast<ComboBoxItem>()
                    .FirstOrDefault(item => string.Equals(item.Tag?.ToString(), tag, StringComparison.OrdinalIgnoreCase));
            }
            if (current.TaskbarDa.HasValue)
                WidgetsCheck.IsChecked = current.TaskbarDa.Value != 0;
            if (current.ShowTaskViewButton.HasValue)
                TaskViewCheck.IsChecked = current.ShowTaskViewButton.Value != 0;
            if (current.HideFileExt.HasValue)
                FileExtensionsCheck.IsChecked = current.HideFileExt.Value == 0;
            if (current.HiddenFiles.HasValue)
                HiddenFilesCheck.IsChecked = current.HiddenFiles.Value == 1;
            if (current.LaunchTo.HasValue)
                ExplorerThisPcCheck.IsChecked = current.LaunchTo.Value == 1;
            if (current.UseCompactMode.HasValue)
                ExplorerCompactViewCheck.IsChecked = current.UseCompactMode.Value != 0;
            if (current.NavPaneShowAllFolders.HasValue)
                ExplorerAllFoldersCheck.IsChecked = current.NavPaneShowAllFolders.Value != 0;
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Could not read current Windows settings; applying changes is still manual. {ex.Message}";
        }
    }

    private void ThemeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || ThemeCombo.SelectedItem is not ComboBoxItem item) return;
        ApplyPreviewTheme(item.Content?.ToString() ?? "Graphite Glass");
    }

    private void ApplyPreviewTheme(string name)
    {
        var (canvas, panel, accent, description) = name switch
        {
            "Silver Mist" => ("#FF151A20", "#CC2B333E", "#FFC4CCD6", "Pale silver on a cool charcoal base."),
            "Obsidian" => ("#FF0B0D11", "#CC1C222B", "#FF8FA7C2", "Near-black surfaces with a muted blue accent."),
            _ => ("#FF11151B", "#CC252C36", "#FFA9B7C8", "Cool silver on graphite.")
        };

        Resources["AccentBrush"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(accent));
        Resources["PanelBrush"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(panel));
        var panelBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(panel));
        ThemeCard.Background = panelBrush;
        WindowsCard.Background = panelBrush;
        IntegrationCard.Background = panelBrush;
        if (BackdropCard is not null) BackdropCard.Background = panelBrush;
        if (StartCard is not null) StartCard.Background = panelBrush;
        if (IconCard is not null) IconCard.Background = panelBrush;
        if (PerformanceCard is not null) PerformanceCard.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(panel));
        SystemCard.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(panel));
        if (ResourceCard is not null) ResourceCard.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(panel));
        UpdatePanelOpacity();
        ThemeDescription.Text = description;
        OpacityValue.Text = $"{OpacitySlider.Value:0}%";
    }

    private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (OpacityValue is not null) OpacityValue.Text = $"{e.NewValue:0}%";
        if (IsLoaded) UpdatePanelOpacity();
    }

    private void UpdatePanelOpacity()
    {
        var opacity = (byte)Math.Round(Math.Clamp(OpacitySlider.Value / 100.0, 0.35, 1.0) * 255);
        var name = (ThemeCombo.SelectedItem as ComboBoxItem)?.Content?.ToString();
        var rgb = name switch
        {
            "Silver Mist" => "#FF2B333E",
            "Obsidian" => "#FF1C222B",
            _ => "#FF252C36"
        };
        var baseColor = (Color)ColorConverter.ConvertFromString(rgb);
        var brush = new SolidColorBrush(Color.FromArgb(opacity, baseColor.R, baseColor.G, baseColor.B));
        ThemeCard.Background = brush;
        WindowsCard.Background = brush;
        IntegrationCard.Background = brush;
        PerformanceCard.Background = brush;
        SystemCard.Background = brush;
        ResourceCard.Background = brush;
        if (BackdropCard is not null) BackdropCard.Background = brush;
        if (StartCard is not null) StartCard.Background = brush;
        if (IconCard is not null) IconCard.Background = brush;
    }

    private async void CheckExplorerRelease_Click(object sender, RoutedEventArgs e)
    {
        ExplorerReleaseStatusText.Text = "Checking the official GitHub release metadata…";
        try
        {
            _verifiedExplorerAsset = null;
            DownloadExplorerReleaseButton.IsEnabled = false;
            var result = await _explorerRelease.CheckLatestAsync();
            if (!result.IsVerified || result.Asset is null)
            {
                ExplorerReleaseStatusText.Text = result.Summary;
                return;
            }

            var asset = result.Asset;
            _verifiedExplorerAsset = asset;
            DownloadExplorerReleaseButton.IsEnabled = true;
            ExplorerReleaseStatusText.Text =
                $"{result.Summary}{Environment.NewLine}Asset: {asset.AssetName} · {asset.SizeBytes:N0} bytes"
                + $"{Environment.NewLine}SHA-256: {asset.Sha256}"
                + $"{Environment.NewLine}Published: {asset.PublishedAt:yyyy-MM-dd}"
                + $"{Environment.NewLine}No file was downloaded or installed.";
        }
        catch (Exception ex)
        {
            ExplorerReleaseStatusText.Text = $"Release check failed: {ex.Message}";
        }
    }

    private async void DownloadExplorerRelease_Click(object sender, RoutedEventArgs e)
    {
        if (_verifiedExplorerAsset is null)
        {
            ExplorerReleaseStatusText.Text = "Verify the official release metadata first.";
            DownloadExplorerReleaseButton.IsEnabled = false;
            return;
        }

        DownloadExplorerReleaseButton.IsEnabled = false;
        ExplorerReleaseStatusText.Text = "Downloading the verified official archive and checking its SHA-256…";
        try
        {
            var path = await _explorerRelease.DownloadVerifiedArchiveAsync(_verifiedExplorerAsset);
            _stagedExplorerArchivePath = path;
            InspectExplorerArchiveButton.IsEnabled = true;
            ExplorerReleaseStatusText.Text =
                $"Archive downloaded and SHA-256 verified.{Environment.NewLine}{path}"
                + $"{Environment.NewLine}The archive has not been extracted, registered or installed.";
        }
        catch (Exception ex)
        {
            ExplorerReleaseStatusText.Text = $"Download or integrity verification failed: {ex.Message}";
        }
        finally
        {
            DownloadExplorerReleaseButton.IsEnabled = _verifiedExplorerAsset is not null;
        }
    }


    private async void CheckTranslucentTbRelease_Click(object sender, RoutedEventArgs e)
    {
        TranslucentTbStatusText.Text = "Checking the official TranslucentTB GitHub release…";
        DownloadTranslucentTbButton.IsEnabled = false;
        _verifiedTranslucentTbAsset = null;
        try
        {
            var result = await _translucentTbRelease.CheckLatestAsync();
            if (!result.IsVerified || result.Asset is null)
            {
                TranslucentTbStatusText.Text = result.Summary;
                return;
            }

            _verifiedTranslucentTbAsset = result.Asset;
            DownloadTranslucentTbButton.IsEnabled = true;
            TranslucentTbStatusText.Text =
                $"{result.Summary}{Environment.NewLine}Asset: {result.Asset.AssetName} · {result.Asset.SizeBytes:N0} bytes"
                + $"{Environment.NewLine}SHA-256: {result.Asset.Sha256}"
                + $"{Environment.NewLine}Published: {result.Asset.PublishedAt:yyyy-MM-dd}"
                + $"{Environment.NewLine}No app is running and startup has not been enabled.";
        }
        catch (Exception ex)
        {
            TranslucentTbStatusText.Text = $"Release check failed: {ex.Message}";
        }
    }

    private async void DownloadTranslucentTbRelease_Click(object sender, RoutedEventArgs e)
    {
        if (_verifiedTranslucentTbAsset is null)
        {
            TranslucentTbStatusText.Text = "Verify the official release metadata first.";
            DownloadTranslucentTbButton.IsEnabled = false;
            return;
        }

        DownloadTranslucentTbButton.IsEnabled = false;
        TranslucentTbStatusText.Text = "Downloading the official portable package and checking its SHA-256…";
        try
        {
            var path = await _translucentTbRelease.DownloadVerifiedArchiveAsync(_verifiedTranslucentTbAsset);
            TranslucentTbStatusText.Text =
                $"Package downloaded and SHA-256 verified.{Environment.NewLine}{path}"
                + $"{Environment.NewLine}Nothing was extracted, launched or added to startup. Run it manually only if you choose to.";
        }
        catch (Exception ex)
        {
            TranslucentTbStatusText.Text = $"Download or integrity verification failed: {ex.Message}";
        }
        finally
        {
            DownloadTranslucentTbButton.IsEnabled = _verifiedTranslucentTbAsset is not null;
        }
    }

    private async void InspectExplorerArchive_Click(object sender, RoutedEventArgs e)
    {
        if (_verifiedExplorerAsset is null || string.IsNullOrWhiteSpace(_stagedExplorerArchivePath))
        {
            ExplorerReleaseStatusText.Text = "Download and verify the official archive first.";
            InspectExplorerArchiveButton.IsEnabled = false;
            return;
        }

        InspectExplorerArchiveButton.IsEnabled = false;
        ExplorerReleaseStatusText.Text = "Rechecking SHA-256 and extracting safe files for inspection…";
        try
        {
            var result = await _explorerArchive.ExtractForInspectionAsync(_stagedExplorerArchivePath, _verifiedExplorerAsset);
            var lines = result.Files.Select(file =>
                $"{(file.Extracted ? "Extracted" : "Skipped")} · {file.RelativePath} · {file.SizeBytes:N0} bytes · SHA-256 {file.Sha256}"
                + (file.Note is null ? string.Empty : $" · {file.Note}"));
            ExplorerReleaseStatusText.Text =
                $"Inspection extraction complete: {result.Files.Count} file(s).{Environment.NewLine}{result.ExtractionDirectory}"
                + Environment.NewLine + string.Join(Environment.NewLine, lines)
                + Environment.NewLine + "No executable, script, registry file or shortcut was extracted or launched. DLLs remain inert; nothing was installed or registered.";
        }
        catch (Exception ex)
        {
            ExplorerReleaseStatusText.Text = $"Archive inspection failed; partial extraction was removed: {ex.Message}";
        }
        finally
        {
            InspectExplorerArchiveButton.IsEnabled = !string.IsNullOrWhiteSpace(_stagedExplorerArchivePath);
        }
    }

    private void RefreshSystemInfo_Click(object sender, RoutedEventArgs e) => RefreshSystemInfo();

    private void RefreshResources_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var snapshot = _resourceUsage.Capture();
            WorkingSetText.Text = ResourceUsageSnapshot.FormatMegabytes(snapshot.WorkingSetBytes);
            PrivateMemoryText.Text = ResourceUsageSnapshot.FormatMegabytes(snapshot.PrivateBytes);
            ManagedHeapText.Text = ResourceUsageSnapshot.FormatMegabytes(snapshot.ManagedHeapBytes);
            ResourceSampleTime.Text = $"Snapshot: {DateTime.Now:HH:mm:ss} · GlassOS process only; no background sampling.";
        }
        catch (Exception ex)
        {
            ResourceSampleTime.Text = $"Resource snapshot unavailable: {ex.Message}";
        }
    }


    private void RefreshSystemInfo()
    {
        try
        {
            var info = _environment.Detect();
            SystemSummary.Text = $"{info.ProductName} · {info.DisplayVersion} · Build {info.Build}";
            SystemDetails.Text = $"Architecture: {info.Architecture}   |   Administrator: {(info.IsAdministrator ? "Yes" : "No")}   |   Explorer process: {(info.IsExplorerRunning ? "Running" : "Not detected")}";
            SystemSupportNote.Text = info.SupportNote;
            var buildNumber = int.TryParse(info.Build.Split('.')[0], out var parsedBuild) ? parsedBuild : 0;
            var architecture = info.Architecture.Equals("x64", StringComparison.OrdinalIgnoreCase)
                ? HostArchitecture.X64
                : info.Architecture.Equals("arm64", StringComparison.OrdinalIgnoreCase)
                    ? HostArchitecture.Arm64
                    : HostArchitecture.Unknown;
            var host = new HostEnvironment(buildNumber, architecture, info.IsWindows11, info.IsAdministrator);
            var assessments = IntegrationCatalog.All.Select(integration =>
            {
                var compatibility = _integrationCompatibility.Assess(integration, host);
                var plan = _installPlans.Create(integration, compatibility);
                var state = plan.Status == InstallPlanStatus.DryRunOnly ? "Preliminary match · dry-run only" : "Blocked";
                return $"{integration.DisplayName}: {state} — {compatibility.Summary}";
            });
            IntegrationStatusText.Text = string.Join(Environment.NewLine, assessments)
                + Environment.NewLine + "No integration is installed or activated by this assessment.";
        }
        catch (Exception ex)
        {
            SystemSummary.Text = "Could not read Windows information.";
            SystemDetails.Text = ex.Message;
            SystemSupportNote.Text = "No system changes were made.";
            IntegrationStatusText.Text = "Compatibility assessment unavailable. Integrations remain manual and inactive.";
        }
    }

    private void PerformanceCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || PerformanceCombo.SelectedItem is not ComboBoxItem item) return;
        ApplyPerformanceMode(item.Content?.ToString() ?? "Balanced");
    }

    private void ApplyPerformanceMode(string mode)
    {
        var lightweight = mode == "Lightweight";
        var maximum = mode == "Maximum visuals";
        OpacitySlider.Value = lightweight ? 100 : maximum ? 62 : 78;
        TransparencyCheck.IsChecked = !lightweight;
        PerformanceDescription.Text = mode switch
        {
            "Lightweight" => "Lightweight: opaque GlassOS panels; Windows transparency is switched off only if you press Apply to Windows. No background service or animation loop.",
            "Maximum visuals" => "Maximum visuals: stronger translucency and Windows transparency. Visual effects may use more GPU resources; actual cost depends on your hardware and Windows build.",
            _ => "Balanced: moderate translucency, no always-running background service or animation loop."
        };
    }

    private ThemeProfile CaptureCurrentProfile()
    {
        var name = (ThemeCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Graphite Glass";
        var profile = name switch
        {
            "Silver Mist" => ThemeProfile.SilverMist(),
            "Obsidian" => new ThemeProfile { Name = "Obsidian", BackgroundHex = "#0B0D11", SurfaceHex = "#1C222B", AccentHex = "#8FA7C2" },
            _ => ThemeProfile.GraphiteGlass()
        };
        profile.SurfaceOpacity = OpacitySlider.Value / 100.0;
        profile.PreferDarkMode = DarkModeCheck.IsChecked == true;
        profile.EnableWindowsTransparency = TransparencyCheck.IsChecked == true;
        profile.UseTaskbarAccent = TaskbarAccentCheck.IsChecked == true;
        profile.AlignTaskbarLeft = (TaskbarAlignmentCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() == "left";
        profile.ShowWidgets = WidgetsCheck.IsChecked == true;
        profile.ShowTaskView = TaskViewCheck.IsChecked == true;
        profile.ShowFileExtensions = FileExtensionsCheck.IsChecked == true;
        profile.ShowHiddenFiles = HiddenFilesCheck.IsChecked == true;
        profile.OpenExplorerToThisPc = ExplorerThisPcCheck.IsChecked == true;
        profile.ExplorerCompactView = ExplorerCompactViewCheck.IsChecked == true;
        profile.ExplorerShowAllFolders = ExplorerAllFoldersCheck.IsChecked == true;
        profile.PerformanceMode = (PerformanceCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Balanced";
        profile.WindowBackdrop = (WindowBackdropCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "mica";
        return profile;
    }

    private void SaveProfile_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var path = _profiles.Save(CaptureCurrentProfile());
            StatusText.Text = $"Theme profile saved: {path}";
        }
        catch (Exception ex) { StatusText.Text = $"Could not save profile: {ex.Message}"; }
    }

    private void ExportProfile_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Export GlassOS theme profile",
                Filter = "GlassOS theme profile (*.json)|*.json",
                DefaultExt = ".json",
                AddExtension = true,
                FileName = "GlassOS-theme.json"
            };
            if (dialog.ShowDialog(this) != true) return;
            _profiles.Export(CaptureCurrentProfile(), dialog.FileName);
            StatusText.Text = $"Theme profile exported: {dialog.FileName}";
        }
        catch (Exception ex) { StatusText.Text = $"Could not export profile: {ex.Message}"; }
    }

    private void ImportProfile_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Import GlassOS theme profile",
                Filter = "GlassOS theme profile (*.json)|*.json",
                CheckFileExists = true,
                Multiselect = false
            };
            if (dialog.ShowDialog(this) != true) return;
            var profile = _profiles.Import(dialog.FileName);
            ApplyImportedProfile(profile);
            StatusText.Text = $"Imported profile '{profile.Name}'. Preview and controls updated; Windows changes only after Apply to Windows.";
        }
        catch (Exception ex) { StatusText.Text = $"Could not import profile: {ex.Message}"; }
    }

    private void ApplyImportedProfile(ThemeProfile profile)
    {
        var item = ThemeCombo.Items.Cast<ComboBoxItem>()
            .FirstOrDefault(x => string.Equals(x.Content?.ToString(), profile.Name, StringComparison.OrdinalIgnoreCase));
        if (item is null)
        {
            item = new ComboBoxItem { Content = profile.Name };
            ThemeCombo.Items.Add(item);
        }
        ThemeCombo.SelectedItem = item;
        var performanceItem = PerformanceCombo.Items.Cast<ComboBoxItem>()
            .FirstOrDefault(x => string.Equals(x.Content?.ToString(), profile.PerformanceMode, StringComparison.OrdinalIgnoreCase));
        if (performanceItem is not null) PerformanceCombo.SelectedItem = performanceItem;
        OpacitySlider.Value = Math.Clamp(profile.SurfaceOpacity * 100, 35, 100);
        DarkModeCheck.IsChecked = profile.PreferDarkMode;
        TransparencyCheck.IsChecked = profile.EnableWindowsTransparency;
        TaskbarAccentCheck.IsChecked = profile.UseTaskbarAccent;
        TaskbarAlignmentCombo.SelectedItem = TaskbarAlignmentCombo.Items.Cast<ComboBoxItem>()
            .FirstOrDefault(x => string.Equals(x.Tag?.ToString(), profile.AlignTaskbarLeft ? "left" : "center", StringComparison.OrdinalIgnoreCase));
        WidgetsCheck.IsChecked = profile.ShowWidgets;
        TaskViewCheck.IsChecked = profile.ShowTaskView;
        FileExtensionsCheck.IsChecked = profile.ShowFileExtensions;
        HiddenFilesCheck.IsChecked = profile.ShowHiddenFiles;
        ExplorerThisPcCheck.IsChecked = profile.OpenExplorerToThisPc;
        ExplorerCompactViewCheck.IsChecked = profile.ExplorerCompactView;
        ExplorerAllFoldersCheck.IsChecked = profile.ExplorerShowAllFolders;
        WindowBackdropCombo.SelectedItem = WindowBackdropCombo.Items.Cast<ComboBoxItem>()
            .FirstOrDefault(x => string.Equals(x.Tag?.ToString(), profile.WindowBackdrop, StringComparison.OrdinalIgnoreCase));
        ApplyPreviewTheme(profile.Name);
        ApplyWindowBackdrop(profile.WindowBackdrop);
    }

    private void LoadProfile_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var profile = _profiles.LoadLatest();
            if (profile is null) { StatusText.Text = "No saved theme profiles found."; return; }
            var item = ThemeCombo.Items.Cast<ComboBoxItem>()
                .FirstOrDefault(x => string.Equals(x.Content?.ToString(), profile.Name, StringComparison.OrdinalIgnoreCase));
            if (item is null)
            {
                item = new ComboBoxItem { Content = profile.Name };
                ThemeCombo.Items.Add(item);
            }
            ThemeCombo.SelectedItem = item;
            var performanceItem = PerformanceCombo.Items.Cast<ComboBoxItem>()
                .FirstOrDefault(x => string.Equals(x.Content?.ToString(), profile.PerformanceMode, StringComparison.OrdinalIgnoreCase));
            if (performanceItem is not null) PerformanceCombo.SelectedItem = performanceItem;
            OpacitySlider.Value = Math.Clamp(profile.SurfaceOpacity * 100, 35, 100);
            DarkModeCheck.IsChecked = profile.PreferDarkMode;
            TransparencyCheck.IsChecked = profile.EnableWindowsTransparency;
            TaskbarAccentCheck.IsChecked = profile.UseTaskbarAccent;
            TaskbarAlignmentCombo.SelectedItem = TaskbarAlignmentCombo.Items.Cast<ComboBoxItem>()
                .FirstOrDefault(x => string.Equals(x.Tag?.ToString(), profile.AlignTaskbarLeft ? "left" : "center", StringComparison.OrdinalIgnoreCase));
            WidgetsCheck.IsChecked = profile.ShowWidgets;
            TaskViewCheck.IsChecked = profile.ShowTaskView;
            FileExtensionsCheck.IsChecked = profile.ShowFileExtensions;
            HiddenFilesCheck.IsChecked = profile.ShowHiddenFiles;
            ExplorerThisPcCheck.IsChecked = profile.OpenExplorerToThisPc;
            ExplorerCompactViewCheck.IsChecked = profile.ExplorerCompactView;
            ExplorerAllFoldersCheck.IsChecked = profile.ExplorerShowAllFolders;
            WindowBackdropCombo.SelectedItem = WindowBackdropCombo.Items.Cast<ComboBoxItem>()
                .FirstOrDefault(x => string.Equals(x.Tag?.ToString(), profile.WindowBackdrop, StringComparison.OrdinalIgnoreCase))
                ?? WindowBackdropCombo.Items.Cast<ComboBoxItem>().FirstOrDefault(x => x.Tag?.ToString() == "mica");
            ApplyWindowBackdrop(profile.WindowBackdrop);
            ApplyPreviewTheme(profile.Name);
            StatusText.Text = $"Loaded profile: {profile.Name}";
        }
        catch (Exception ex) { StatusText.Text = $"Could not load profile: {ex.Message}"; }
    }

    private void Backup_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var path = _backups.Save(_appearance.Capture());
            StatusText.Text = $"Backup saved: {path}";
        }
        catch (Exception ex) { StatusText.Text = $"Backup failed: {ex.Message}"; }
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var backupPath = _backups.Save(_appearance.Capture());
            var alignLeft = (TaskbarAlignmentCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() == "left";
            _appearance.Apply(
                DarkModeCheck.IsChecked == true,
                TransparencyCheck.IsChecked == true,
                TaskbarAccentCheck.IsChecked == true,
                alignLeft,
                WidgetsCheck.IsChecked == true,
                TaskViewCheck.IsChecked == true,
                FileExtensionsCheck.IsChecked == true,
                HiddenFilesCheck.IsChecked == true,
                ExplorerThisPcCheck.IsChecked == true,
                ExplorerCompactViewCheck.IsChecked == true,
                ExplorerAllFoldersCheck.IsChecked == true);
            StatusText.Text = $"Settings applied. Automatic backup: {Path.GetFileName(backupPath)}. Windows may take a moment to refresh shell surfaces.";
        }
        catch (Exception ex) { StatusText.Text = $"Could not apply settings: {ex.Message}"; }
    }

    private void Restore_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var latest = _backups.ListBackups().FirstOrDefault();
            if (latest is null) { StatusText.Text = "No GlassOS backups found."; return; }
            var snapshot = _backups.Load<WindowsAppearanceService.AppearanceSnapshot>(latest);
            if (snapshot is null) { StatusText.Text = "The selected backup could not be read."; return; }
            _appearance.Restore(snapshot);
            StatusText.Text = $"Restored settings from {Path.GetFileName(latest)}.";
        }
        catch (Exception ex) { StatusText.Text = $"Restore failed: {ex.Message}"; }
    }

    private void OpenExplorer_Click(object sender, RoutedEventArgs e) => OpenExplorerTarget(null);

    private void OpenThisPc_Click(object sender, RoutedEventArgs e) => OpenExplorerTarget("shell:MyComputerFolder");

    private void OpenDownloads_Click(object sender, RoutedEventArgs e) => OpenExplorerTarget("shell:Downloads");

    private void OpenFolderOptions_Click(object sender, RoutedEventArgs e) => OpenExplorerTarget("shell:FolderOptions");

    private void OpenColorsSettings_Click(object sender, RoutedEventArgs e) => OpenWindowsPage("ms-settings:colors");

    private void OpenExplorerTarget(string? target)
    {
        try
        {
            var start = new ProcessStartInfo
            {
                FileName = "explorer.exe",
                UseShellExecute = true
            };
            if (!string.IsNullOrWhiteSpace(target)) start.Arguments = target;
            Process.Start(start);
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Could not open File Explorer: {ex.Message}";
        }
    }

    private void OpenStartSettings_Click(object sender, RoutedEventArgs e) => OpenWindowsPage("ms-settings:personalization-start");

    private void OpenTaskbarSettings_Click(object sender, RoutedEventArgs e) => OpenWindowsPage("ms-settings:taskbar");

    private void OpenWindowsIconSettings_Click(object sender, RoutedEventArgs e) => OpenWindowsPage("ms-settings:themes");

    private void OpenStartFolder_Click(object sender, RoutedEventArgs e) => OpenExplorerTarget("shell:Start Menu");

    private void OpenWindowsPage(string page)
    {
        try
        {
            Process.Start(new ProcessStartInfo(page) { UseShellExecute = true });
            StatusText.Text = $"Opened Windows settings: {page}";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Could not open Windows settings: {ex.Message}";
        }
    }

    private void OpenProject_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string url } || !Uri.TryCreate(url, UriKind.Absolute, out var uri)) return;
        try { Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true }); }
        catch (Exception ex) { StatusText.Text = $"Could not open project page: {ex.Message}"; }
    }
}
