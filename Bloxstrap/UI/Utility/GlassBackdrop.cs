using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace Bloxstrap.UI.Utility
{
    static class GlassBackdrop
    {
        private const int WCA_ACCENT_POLICY = 19;

        private const int ACCENT_DISABLED = 0;
        private const int ACCENT_ENABLE_ACRYLICBLURBEHIND = 4;

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;

        private const int DWMSBT_NONE = 1;
        private const int DWMSBT_TRANSIENTWINDOW = 3;

        // Windows 11 22H2 and newer support the system backdrop API for acrylic.
        private static bool UseSystemBackdrop => Environment.OSVersion.Version.Build >= 22621;

        // A window background that is essentially invisible but keeps every pixel
        // input-relevant. With a fully transparent background, WPF layered windows
        // let mouse clicks in empty areas fall through to whatever is behind the
        // window, so we keep a 1-alpha backdrop just for hit testing.
        private static readonly SolidColorBrush HitTestOnlyBackground =
            new(Color.FromArgb(1, 0, 0, 0));

        [StructLayout(LayoutKind.Sequential)]
        private struct AccentPolicy
        {
            public int AccentState;
            public int AccentFlags;
            public uint GradientColor;
            public int AnimationId;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WindowCompositionAttributeData
        {
            public int Attribute;
            public IntPtr Data;
            public int SizeOfData;
        }

        [DllImport("user32.dll")]
        private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        public static void Apply(Window window)
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero)
                return;

            RemoveBackground(window);

            if (UseSystemBackdrop)
            {
                int darkMode = 1;
                DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));

                int backdrop = DWMSBT_TRANSIENTWINDOW;
                DwmSetWindowAttribute(handle, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
            }
            else
            {
                SetAccentPolicy(handle, ACCENT_ENABLE_ACRYLICBLURBEHIND, 0xCC1A1A1A);
            }
        }

        public static void Remove(Window window)
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero)
                return;

            if (UseSystemBackdrop)
            {
                int backdrop = DWMSBT_NONE;
                DwmSetWindowAttribute(handle, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
            }
            else
            {
                SetAccentPolicy(handle, ACCENT_DISABLED, 0);
            }

            window.SetResourceReference(Control.BackgroundProperty, "ApplicationBackgroundBrush");

            if (PresentationSource.FromVisual(window) is HwndSource source && source.CompositionTarget != null)
                source.CompositionTarget.BackgroundColor = SystemColors.WindowColor;

            // Restore the window's own backdrop (for example Mica) when leaving glass.
            if (window is UiWindow uiWindow &&
                uiWindow.WindowBackdropType is not (BackgroundType.Unknown or BackgroundType.None or BackgroundType.Disable))
            {
                Background.Apply(window, uiWindow.WindowBackdropType);
            }
        }

        private static void RemoveBackground(Window window)
        {
            window.Background = HitTestOnlyBackground;

            if (PresentationSource.FromVisual(window) is HwndSource source && source.CompositionTarget != null)
                source.CompositionTarget.BackgroundColor = Colors.Transparent;
        }

        private static void SetAccentPolicy(IntPtr handle, int accentState, uint gradientColor)
        {
            var accentPolicy = new AccentPolicy
            {
                AccentState = accentState,
                AccentFlags = 2,
                GradientColor = gradientColor
            };

            int size = Marshal.SizeOf(accentPolicy);
            IntPtr ptr = Marshal.AllocHGlobal(size);

            try
            {
                Marshal.StructureToPtr(accentPolicy, ptr, false);

                var data = new WindowCompositionAttributeData
                {
                    Attribute = WCA_ACCENT_POLICY,
                    Data = ptr,
                    SizeOfData = size
                };

                SetWindowCompositionAttribute(handle, ref data);
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }
    }
}
