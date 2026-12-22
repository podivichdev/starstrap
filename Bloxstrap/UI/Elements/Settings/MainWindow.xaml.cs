using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

using Wpf.Ui.Controls.Interfaces;
using Wpf.Ui.Mvvm.Contracts;

using Bloxstrap.Enums;
using Bloxstrap.UI.Elements.Base;
using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.UI.Elements.Settings
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : INavigationWindow
    {
        private enum MainTab
        {
            Home,
            Settings
        }

        private Models.Persistable.WindowState _state => App.State.Prop.SettingsWindow;

        private readonly MainWindowViewModel _viewModel;

        private MainTab _activeTab;
        private bool _updatingTabs;

        public NextAction CloseAction = NextAction.Terminate;

        public MainWindow(bool showAlreadyRunningWarning, bool startOnSettings = false)
        {
            _viewModel = new MainWindowViewModel();
            _activeTab = startOnSettings ? MainTab.Settings : MainTab.Home;

            _viewModel.RequestSaveNoticeEvent += (_, _) => SettingsSavedSnackbar.Show();
            _viewModel.RequestCloseWindowEvent += (_, _) => Close();
            _viewModel.RequestBackEvent += (_, _) => BackToLaunchMenu();
            _viewModel.RequestReloadEvent += (_, _) => ReloadWindow();
            _viewModel.LaunchMenu.CloseWindowRequest += HandleLaunchRequest;

            DataContext = _viewModel;

            InitializeComponent();

            App.Logger.WriteLine("MainWindow", "Initializing main window");

            ShowTab(_activeTab);
            UpdateLogo();
            _ = _viewModel.LaunchMenu.LoadChangelogAsync();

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

            // Ignore sizes saved by older builds that are below the new
            // standard window minimums, so the new default size is used.
            bool hasSavedSize = _state.Width >= MinWidth && _state.Height >= MinHeight;

            if (hasSavedSize)
            {
                this.Width = _state.Width;
                this.Height = _state.Height;
            }

            if (hasSavedSize && _state.Left > 0 && _state.Top > 0)
            {
                this.WindowStartupLocation = WindowStartupLocation.Manual;
                this.Left = _state.Left;
                this.Top = _state.Top;
            }
        }

        private void ShowTab(MainTab tab)
        {
            _activeTab = tab;

            if (HomeView is not null)
            {
                HomeView.Visibility = tab == MainTab.Home ? Visibility.Visible : Visibility.Collapsed;
                SettingsRoot.Visibility = tab == MainTab.Settings ? Visibility.Visible : Visibility.Collapsed;
            }

            if (HomeTabButton is not null && SettingsTabButton is not null)
            {
                _updatingTabs = true;
                HomeTabButton.IsChecked = tab == MainTab.Home;
                SettingsTabButton.IsChecked = tab == MainTab.Settings;
                _updatingTabs = false;
            }

            if (tab == MainTab.Home)
                UpdateLogo();
        }

        private void UpdateLogo()
        {
            string logoFilename = "WordmarkDark.png";

            if (WpfUiWindow.ActiveTheme.GetFinal() == Theme.Light)
                logoFilename = "WordmarkLight.png";

            Logo.Source = new BitmapImage(new Uri($"pack://application:,,,/Resources/{logoFilename}"));
        }

        private void HomeTab_Checked(object sender, RoutedEventArgs e)
        {
            if (_updatingTabs)
                return;

            ShowTab(MainTab.Home);
        }

        private void SettingsTab_Checked(object sender, RoutedEventArgs e)
        {
            if (_updatingTabs)
                return;

            ShowTab(MainTab.Settings);
        }

        private void HandleLaunchRequest(object? sender, NextAction action)
        {
            if (action == NextAction.LaunchSettings)
            {
                ShowTab(MainTab.Settings);
                return;
            }

            CloseAction = action;
            Close();
        }

        private async void ShowAlreadyRunningSnackbar()
        {
            await Task.Delay(500); // wait for everything to finish loading
            AlreadyRunningSnackbar.Show();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (SaveButton.Template.FindName("ButtonRoot", SaveButton) is FrameworkElement root)
            {
                var scale = new ScaleTransform(1, 1);
                root.RenderTransform = scale;

                var bounce = new DoubleAnimationUsingKeyFrames();
                bounce.KeyFrames.Add(new EasingDoubleKeyFrame(0.93, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(70)), new QuadraticEase { EasingMode = EasingMode.EaseOut }));
                bounce.KeyFrames.Add(new EasingDoubleKeyFrame(1.03, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(160)), new QuadraticEase { EasingMode = EasingMode.EaseOut }));
                bounce.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(280)), new QuadraticEase { EasingMode = EasingMode.EaseInOut }));

                scale.BeginAnimation(ScaleTransform.ScaleXProperty, bounce);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, bounce.Clone());
            }

            if (SaveButton.Template.FindName("ConfirmBorder", SaveButton) is Border confirmBorder)
            {
                var flash = new DoubleAnimationUsingKeyFrames();
                flash.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(90)), new QuadraticEase { EasingMode = EasingMode.EaseOut }));
                flash.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(360))));
                flash.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(620)), new QuadraticEase { EasingMode = EasingMode.EaseIn }));

                confirmBorder.BeginAnimation(OpacityProperty, flash);
            }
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
            // current handler first to avoid running it twice.
            Closing -= WpfUiWindow_Closing;

            // Named elements are registered in the window's name scope, so use
            // a fresh one to let the XAML be loaded again in the same window.
            // Replace the resource dictionary instead of clearing it: a cleared
            // dictionary still has its DeferrableContent initialized and loading
            // the XAML again throws "ResourceDictionary cannot be initialized again".
            Resources = new ResourceDictionary();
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
            ApplyTheme(App.Settings.Prop.Theme);

            ShowTab(_activeTab);
            UpdateLogo();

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

        private void BackToLaunchMenu() => ShowTab(MainTab.Home);

        private void WpfUiWindow_Closing(object sender, CancelEventArgs e)
        {
            if (App.FastFlags.Changed || App.PendingSettingTasks.Any())
            {
                var result = Frontend.ShowMessageBox(Strings.Menu_UnsavedChanges, MessageBoxImage.Warning, MessageBoxButton.YesNo);

                if (result != MessageBoxResult.Yes)
                {
                    e.Cancel = true;
                    CloseAction = NextAction.Terminate;
                }
            }

            _state.Width = this.Width;
            _state.Height = this.Height;

            _state.Top = this.Top;
            _state.Left = this.Left;

            App.State.Save();
        }
    }
}
