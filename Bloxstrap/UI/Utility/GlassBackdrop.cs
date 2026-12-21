using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;

using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace Bloxstrap.UI.Utility
{
    static class GlassBackdrop
    {
        private const int WCA_ACCENT_POLICY = 19;

        private const int ACCENT_DISABLED = 0;
        private const int ACCENT_ENABLE_BLURBEHIND = 3;

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;

        private const int DWMSBT_NONE = 1;
        private const int DWMSBT_TRANSIENTWINDOW = 3;

        private const uint AcrylicTint = 0xCC1A1A1A;

        // Windows 11 22H2 and newer support the system backdrop API for acrylic.
        private static bool UseSystemBackdrop => Environment.OSVersion.Version.Build >= 22621;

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

            // The acrylic is painted by DWM behind a normal (non-layered) window.
            // Layered windows (AllowsTransparency) force WPF into software
            // rendering, which makes dragging slow and duplicates the cursor.
            MakeBackgroundTransparent(window);

            if (UseSystemBackdrop)
            {
                // The system backdrop needs the glass frame extended over the
                // whole client area.
                SetGlassFrameThickness(window, -1);

                int darkMode = 1;
                DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));

                int backdrop = DWMSBT_TRANSIENTWINDOW;
                DwmSetWindowAttribute(handle, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
            }
            else
            {
                // SetWindowCompositionAttribute blur is only visible when the
                // glass frame is not extended over the client area. Plain blur
                // is used instead of acrylic because acrylic makes dragging and
                // resizing lag on Windows 10.
                SetGlassFrameThickness(window, 0);
                SetAccentPolicy(handle, ACCENT_ENABLE_BLURBEHIND, AcrylicTint);
            }
        }

        public static void Remove(Window window)
        {
            var handle = new WindowInteropHelper(window).Handle;

            if (handle != IntPtr.Zero)
            {
                if (UseSystemBackdrop)
                {
                    int backdrop = DWMSBT_NONE;
                    DwmSetWindowAttribute(handle, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
                }
                else
                {
                    SetAccentPolicy(handle, ACCENT_DISABLED, 0);
                    SetGlassFrameThickness(window, -1);
                }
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

        private static void MakeBackgroundTransparent(Window window)
        {
            // A normal window has no click-through: every pixel of the client
            // area still belongs to the window, even where the acrylic shows.
            window.Background = Brushes.Transparent;

            if (PresentationSource.FromVisual(window) is HwndSource source && source.CompositionTarget != null)
                source.CompositionTarget.BackgroundColor = Colors.Transparent;
        }

        private static void SetGlassFrameThickness(Window window, double thickness)
        {
            var chrome = WindowChrome.GetWindowChrome(window);
            if (chrome == null)
                return;

            if (Math.Abs(chrome.GlassFrameThickness.Left - thickness) < 0.5 &&
                Math.Abs(chrome.GlassFrameThickness.Top - thickness) < 0.5 &&
                Math.Abs(chrome.GlassFrameThickness.Right - thickness) < 0.5 &&
                Math.Abs(chrome.GlassFrameThickness.Bottom - thickness) < 0.5)
                return;

            WindowChrome.SetWindowChrome(window, new WindowChrome
            {
                CaptionHeight = chrome.CaptionHeight,
                CornerRadius = chrome.CornerRadius,
                GlassFrameThickness = new Thickness(thickness),
                ResizeBorderThickness = chrome.ResizeBorderThickness,
                UseAeroCaptionButtons = chrome.UseAeroCaptionButtons,
                NonClientFrameEdges = chrome.NonClientFrameEdges
            });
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
