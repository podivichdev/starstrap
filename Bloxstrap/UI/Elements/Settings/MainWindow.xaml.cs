using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Threading;

using Wpf.Ui.Controls.Interfaces;
using Wpf.Ui.Mvvm.Contracts;

using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.UI.Elements.Settings
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : INavigationWindow
    {
        private Models.Persistable.WindowState _state => App.State.Prop.SettingsWindow;

        private readonly MainWindowViewModel _viewModel;

        private bool _returnToLaunchMenu;

        public MainWindow(bool showAlreadyRunningWarning)
        {
            _viewModel = new MainWindowViewModel();

            _viewModel.RequestSaveNoticeEvent += (_, _) => SettingsSavedSnackbar.Show();
            _viewModel.RequestCloseWindowEvent += (_, _) => Close();
            _viewModel.RequestBackEvent += (_, _) => BackToLaunchMenu();
            _viewModel.RequestReloadEvent += (_, _) => ReloadWindow();

            DataContext = _viewModel;
            
            InitializeComponent();

            App.Logger.WriteLine("MainWindow", "Initializing settings window");

            if (showAlreadyRunningWarning)
                ShowAlreadyRunningSnackbar();

            LoadState();
        }

        public void LoadState()
        {
            if (_state.Left > SystemParameters.VirtualScreenWidth)
                _state.Left = 0;

            if (_state.Top > SystemParameters.VirtualScreenHeight)
                _state.Top = 0;

            if (_state.Width > 0)
                this.Width = _state.Width;

            if (_state.Height > 0)
                this.Height = _state.Height;

            if (_state.Left > 0 && _state.Top > 0)
            {
                this.WindowStartupLocation = WindowStartupLocation.Manual;
                this.Left = _state.Left;
                this.Top = _state.Top;
            }
        }

        private async void ShowAlreadyRunningSnackbar()
        {
            await Task.Delay(500); // wait for everything to finish loading
            AlreadyRunningSnackbar.Show();
        }

        private void ReloadWindow()
        {
            Type? pageType = RootFrame.Content?.GetType();
            int pageIndex = RootNavigation.SelectedPageIndex;

            var bounds = this.WindowState == System.Windows.WindowState.Normal
                ? new Rect(Left, Top, Width, Height)
                : RestoreBounds;
            System.Windows.WindowState windowState = this.WindowState;

            // The XAML load reconnects the window events, so detach the
            // current handlers first to avoid running them twice.
            Closing -= WpfUiWindow_Closing;
            Closed -= WpfUiWindow_Closed;

            // Named elements are registered in the window's name scope, so use
            // a fresh one to let the XAML be loaded again in the same window.
            NameScope.SetNameScope(this, new NameScope());
            Application.LoadComponent(this, new Uri("/Starstrap;component/ui/elements/settings/mainwindow.xaml", UriKind.Relative));

            DataContext = _viewModel;

            // Loading the XAML resets the window geometry, so restore it.
            this.WindowState = System.Windows.WindowState.Normal;
            Left = bounds.Left;
            Top = bounds.Top;
            Width = bounds.Width;
            Height = bounds.Height;
            this.WindowState = windowState;

            FlowDirection = Locale.RightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

            Locale.ApplyFont(this);

            // Re-apply the backdrop in case the Glass theme needs its transparent background.
            ApplyTheme();

            // Wait for the new navigation control to bind its frame before restoring the page.
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (pageType is not null)
                    RootNavigation.Navigate(pageType);
                else if (pageIndex >= 0)
                    RootNavigation.SelectedPageIndex = pageIndex;
            }), DispatcherPriority.ContextIdle);
        }

        #region INavigationWindow methods

        public Frame GetFrame() => RootFrame;

        public INavigation GetNavigation() => RootNavigation;

        public bool Navigate(Type pageType) => RootNavigation.Navigate(pageType);

        public void SetPageService(IPageService pageService) => RootNavigation.PageService = pageService;

        public void ShowWindow() => Show();

        public void CloseWindow() => Close();

        #endregion INavigationWindow methods

        private void BackToLaunchMenu()
        {
            _returnToLaunchMenu = true;
            Close();
        }

        private void WpfUiWindow_Closing(object sender, CancelEventArgs e)
        {
            if (App.FastFlags.Changed || App.PendingSettingTasks.Any())
            {
                var result = Frontend.ShowMessageBox(Strings.Menu_UnsavedChanges, MessageBoxImage.Warning, MessageBoxButton.YesNo);

                if (result != MessageBoxResult.Yes)
                {
                    e.Cancel = true;
                    _returnToLaunchMenu = false;
                }
            }
            
            _state.Width = this.Width;
            _state.Height = this.Height;

            _state.Top = this.Top;
            _state.Left = this.Left;

            App.State.Save();
        }

        private void WpfUiWindow_Closed(object sender, EventArgs e)
        {
            if (_returnToLaunchMenu)
            {
                // Show the main launch menu again once the settings window has
                // fully closed and the settings interlock has been released.
                Dispatcher.BeginInvoke(new Action(() => LaunchHandler.LaunchMenu()), DispatcherPriority.Background);
                return;
            }

            if (App.LaunchSettings.TestModeFlag.Active)
                LaunchHandler.LaunchRoblox(LaunchMode.Player);
            else
                App.SoftTerminate();
        }
    }
}
