using System.Windows;
using System.Windows.Interop;
using System.Windows.Navigation;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;
using Wpf.Ui.Mvvm.Contracts;
using Wpf.Ui.Mvvm.Services;

using Bloxstrap.UI.Utility;

namespace Bloxstrap.UI.Elements.Base
{
    public abstract class WpfUiWindow : UiWindow
    {
        private readonly IThemeService _themeService = new ThemeService();
        private bool _useGlass;
        private bool _glassApplied;

        public WpfUiWindow()
        {
            // Segoe UI is the default UI font; Thai locale switches to Noto Sans Thai.
            Locale.ApplyFont(this);

            // The acrylic backdrop is painted by DWM behind a normal window, so
            // AllowsTransparency stays disabled. A layered window would force
            // software rendering (slow dragging) and duplicate the cursor.
            ApplyTheme();
        }

        public void ApplyTheme()
        {
            const int customThemeIndex = 2; // index for CustomTheme merged dictionary

            var theme = App.Settings.Prop.Theme.GetFinal();

            _themeService.SetTheme(theme.IsDark() ? ThemeType.Dark : ThemeType.Light);
            _themeService.SetSystemAccent();

            // there doesn't seem to be a way to query the name for merged dictionaries
            var dict = new ResourceDictionary { Source = new Uri($"pack://application:,,,/UI/Style/{Enum.GetName(theme)}.xaml") };
            Application.Current.Resources.MergedDictionaries[customThemeIndex] = dict;

            _useGlass = theme == Enums.Theme.Glass;

            if (new WindowInteropHelper(this).Handle != IntPtr.Zero)
                UpdateBackdrop();

#if QA_BUILD
            this.BorderBrush = System.Windows.Media.Brushes.Red;
            this.BorderThickness = new Thickness(4);
#endif
        }

        private void UpdateBackdrop()
        {
            if (_useGlass)
            {
                GlassBackdrop.Apply(this);
                _glassApplied = true;
            }
            else if (_glassApplied)
            {
                GlassBackdrop.Remove(this);
                _glassApplied = false;
            }
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            if (App.Settings.Prop.WPFSoftwareRender || App.LaunchSettings.NoGPUFlag.Active)
            {
                if (PresentationSource.FromVisual(this) is HwndSource hwndSource)
                    hwndSource.CompositionTarget.RenderMode = RenderMode.SoftwareOnly;
            }

            base.OnSourceInitialized(e);

            UpdateBackdrop();
        }

        protected void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            Utilities.ShellExecute(e.Uri.AbsoluteUri);
        }
    }
}
