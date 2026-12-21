using System.Windows;
using System.Windows.Input;
using Bloxstrap.UI.Elements.About;
using Bloxstrap.UI.Elements.Base;
using Bloxstrap.UI.ViewModels.Installer;
using CommunityToolkit.Mvvm.Input;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public class MainWindowViewModel : NotifyPropertyChangedViewModel
    {
        public LaunchMenuViewModel LaunchMenu { get; } = new();

        public ICommand OpenAboutCommand => new RelayCommand(OpenAbout);
        
        public ICommand SaveSettingsCommand => new RelayCommand(SaveSettings);
        
        public ICommand CloseWindowCommand => new RelayCommand(CloseWindow);

        public ICommand BackWindowCommand => new RelayCommand(BackWindow);

        public EventHandler? RequestSaveNoticeEvent;
        
        public EventHandler? RequestCloseWindowEvent;

        public EventHandler? RequestBackEvent;

        public EventHandler? RequestReloadEvent;

        public bool TestModeEnabled
        {
            get => App.LaunchSettings.TestModeFlag.Active;
            set
            {
                if (value)
                {
                    var result = Frontend.ShowMessageBox(Strings.Menu_TestMode_Prompt, MessageBoxImage.Information, MessageBoxButton.YesNo);

                    if (result != MessageBoxResult.Yes)
                        return;
                }

                App.LaunchSettings.TestModeFlag.Active = value;
            }
        }

        private void OpenAbout() => new MainWindow().ShowDialog();

        private void CloseWindow() => RequestCloseWindowEvent?.Invoke(this, EventArgs.Empty);

        private void BackWindow() => RequestBackEvent?.Invoke(this, EventArgs.Empty);

        private void SaveSettings()
        {
            const string LOG_IDENT = "MainWindowViewModel::SaveSettings";

            App.Settings.Save();
            App.State.Save();
            App.FastFlags.Save();

            bool reloadUi = false;

            if (Locale.CurrentIdentifier != App.Settings.Prop.Locale)
            {
                Locale.Set(App.Settings.Prop.Locale);
                reloadUi = true;
            }

            if (Locale.CurrentFontIdentifier != App.Settings.Prop.Font)
            {
                Locale.SetFont(App.Settings.Prop.Font);
                App.Settings.Prop.Font = Locale.CurrentFontIdentifier;
                reloadUi = true;
            }

            if (WpfUiWindow.ActiveTheme != App.Settings.Prop.Theme)
                reloadUi = true;

            if (reloadUi)
                RequestReloadEvent?.Invoke(this, EventArgs.Empty);

            foreach (var pair in App.PendingSettingTasks)
            {
                var task = pair.Value;

                if (task.Changed)
                {
                    App.Logger.WriteLine(LOG_IDENT, $"Executing pending task '{task}'");
                    task.Execute();
                }
            }

            App.PendingSettingTasks.Clear();

            RequestSaveNoticeEvent?.Invoke(this, EventArgs.Empty);
        }
    }
}
