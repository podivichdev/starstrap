using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using ICSharpCode.SharpZipLib.Zip;
using Microsoft.Win32;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public class BloxstrapViewModel : NotifyPropertyChangedViewModel
    {
        public WebEnvironment[] WebEnvironments => Enum.GetValues<WebEnvironment>();

        public bool UpdateCheckingEnabled
        {
            get => App.Settings.Prop.CheckForUpdates;
            set => App.Settings.Prop.CheckForUpdates = value;
        }

        public bool AnalyticsEnabled
        {
            get => App.Settings.Prop.EnableAnalytics;
            set => App.Settings.Prop.EnableAnalytics = value;
        }

        public bool TestModeEnabled
        {
            get => App.LaunchSettings.TestModeFlag.Active;
            set
            {
                if (value)
                {
                    var result = Frontend.ShowMessageBox(Strings.Menu_TestMode_Prompt, MessageBoxImage.Information, MessageBoxButton.YesNo);

                    if (result != MessageBoxResult.Yes)
                    {
                        OnPropertyChanged(nameof(TestModeEnabled));
                        return;
                    }
                }

                App.LaunchSettings.TestModeFlag.Active = value;
                OnPropertyChanged(nameof(TestModeEnabled));
            }
        }

        public WebEnvironment WebEnvironment
        {
            get => App.Settings.Prop.WebEnvironment;
            set => App.Settings.Prop.WebEnvironment = value;
        }

        public Visibility WebEnvironmentVisibility => App.Settings.Prop.DeveloperMode ? Visibility.Visible : Visibility.Collapsed;

        public bool ShouldExportConfig { get; set; } = true;

        public bool ShouldExportLogs { get; set; } = true;

        private bool _isCheckingForUpdates;

        public bool IsNotCheckingForUpdates => !_isCheckingForUpdates;

        public ICommand ExportDataCommand => new RelayCommand(ExportData);

        public ICommand CheckForUpdatesCommand => new RelayCommand(CheckForUpdates);

        public ICommand UninstallCommand => new RelayCommand(Uninstall);

        private async void CheckForUpdates()
        {
            const string LOG_IDENT = "BloxstrapViewModel::CheckForUpdates";

            if (_isCheckingForUpdates)
                return;

            _isCheckingForUpdates = true;
            OnPropertyChanged(nameof(IsNotCheckingForUpdates));

            try
            {
                App.Logger.WriteLine(LOG_IDENT, "Checking for updates...");

                var releaseInfo = await App.GetLatestRelease();

                if (releaseInfo is null)
                {
                    Frontend.ShowMessageBox(Strings.Menu_Bloxstrap_CheckUpdates_Failed, MessageBoxImage.Error);
                    return;
                }

                var versionComparison = Utilities.CompareVersions(App.Version, releaseInfo.TagName);

                if (versionComparison != VersionComparison.LessThan)
                {
                    Frontend.ShowMessageBox(
                        String.Format(Strings.Menu_Bloxstrap_CheckUpdates_UpToDate, App.Version),
                        MessageBoxImage.Information
                    );
                    return;
                }

                var result = Frontend.ShowMessageBox(
                    String.Format(Strings.Menu_Bloxstrap_CheckUpdates_Available, releaseInfo.TagName, App.Version),
                    MessageBoxImage.Information,
                    MessageBoxButton.YesNo,
                    MessageBoxResult.Yes
                );

                if (result != MessageBoxResult.Yes)
                    return;

                if (releaseInfo.Assets is null || releaseInfo.Assets.Count == 0)
                {
                    Frontend.ShowMessageBox(Strings.Menu_Bloxstrap_CheckUpdates_Failed, MessageBoxImage.Error);
                    return;
                }

                string downloadLocation;

                try
                {
                    downloadLocation = await App.DownloadUpdate(releaseInfo);
                }
                catch (Exception ex)
                {
                    App.Logger.WriteLine(LOG_IDENT, $"Failed to download {releaseInfo.TagName}");
                    App.Logger.WriteException(LOG_IDENT, ex);

                    Frontend.ShowMessageBox(
                        String.Format(Strings.Bootstrapper_AutoUpdateFailed, releaseInfo.TagName),
                        MessageBoxImage.Error
                    );
                    return;
                }

                App.Logger.WriteLine(LOG_IDENT, $"Update {releaseInfo.TagName} downloaded, starting updater");

                App.StartUpdater(downloadLocation, releaseInfo.TagName, App.LaunchSettings.RobloxLaunchMode);

                // Release the running executable so the updater can replace it.
                App.Terminate();
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, "Failed to check for updates");
                App.Logger.WriteException(LOG_IDENT, ex);
                Frontend.ShowMessageBox(Strings.Menu_Bloxstrap_CheckUpdates_Failed, MessageBoxImage.Error);
            }
            finally
            {
                _isCheckingForUpdates = false;
                OnPropertyChanged(nameof(IsNotCheckingForUpdates));
            }
        }

        private void Uninstall()
        {
            const string LOG_IDENT = "BloxstrapViewModel::Uninstall";

            var result = Frontend.ShowMessageBox(
                Strings.Menu_Bloxstrap_Uninstall_Confirm,
                MessageBoxImage.Warning,
                MessageBoxButton.YesNo,
                MessageBoxResult.No
            );

            if (result != MessageBoxResult.Yes)
                return;

            App.Logger.WriteLine(LOG_IDENT, "User requested a full uninstall");

            if (!global::Bloxstrap.Installer.DoUninstall(false))
                return;

            Frontend.ShowMessageBox(Strings.Bootstrapper_SuccessfullyUninstalled, MessageBoxImage.Information);

            App.Terminate();
        }

        private void ExportData()
        {
            string timestamp = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'");

            var dialog = new SaveFileDialog 
            { 
                FileName = $"starstrap-export-{timestamp}.zip",
                Filter = $"{Strings.FileTypes_ZipArchive}|*.zip" 
            };

            if (dialog.ShowDialog() != true)
                return;

            using var memStream = new MemoryStream();
            using var zipStream = new ZipOutputStream(memStream);

            if (ShouldExportConfig)
            {
                var files = new List<string>()
                {
                    App.Settings.FileLocation,
                    App.State.FileLocation,
                    App.FastFlags.FileLocation
                };

                AddFilesToZipStream(zipStream, files, "Config/");
            }

            if (ShouldExportLogs && Directory.Exists(Paths.Logs))
            {
                var files = Directory.GetFiles(Paths.Logs)
                    .Where(x => !x.Equals(App.Logger.FileLocation, StringComparison.OrdinalIgnoreCase));

                AddFilesToZipStream(zipStream, files, "Logs/");
            }

            zipStream.CloseEntry();
            zipStream.Finish();
            memStream.Position = 0;

            using var outputStream = File.OpenWrite(dialog.FileName);
            memStream.CopyTo(outputStream);

            Process.Start("explorer.exe", $"/select,\"{dialog.FileName}\"");
        }

        private void AddFilesToZipStream(ZipOutputStream zipStream, IEnumerable<string> files, string directory)
        {
            const string LOG_IDENT = "BloxstrapViewModel::AddFilesToZipStream";

            foreach (string file in files)
            {
                if (!File.Exists(file))
                    continue;

                try
                {
                    using FileStream fileStream = File.OpenRead(file);

                    var entry = new ZipEntry(directory + Path.GetFileName(file));
                    entry.DateTime = DateTime.Now;

                    zipStream.PutNextEntry(entry);

                    fileStream.CopyTo(zipStream);
                }
                catch (IOException ex)
                {
                    App.Logger.WriteLine(LOG_IDENT, $"Failed to open '{file}'");
                    App.Logger.WriteException(LOG_IDENT, ex);
                }
            }
        }
    }
}
