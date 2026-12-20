using System.Drawing;
using System.IO;
using System.Windows.Media.Imaging;
using System.Windows.Media;

namespace Bloxstrap.Extensions
{
    public static class IconEx
    {
        public static Icon GetSized(this Icon icon, int width, int height) => new(icon, new Size(width, height));

        public static ImageSource GetImageSource(this Icon icon, bool handleException = true)
        {
            using MemoryStream stream = new();
            icon.Save(stream);
            stream.Seek(0, SeekOrigin.Begin);

            try
            {
                IconBitmapDecoder decoder = new(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);

                BitmapFrame? largestFrame = null;
                foreach (BitmapFrame frame in decoder.Frames)
                {
                    if (largestFrame is null || frame.PixelWidth > largestFrame.PixelWidth)
                        largestFrame = frame;
                }

                if (largestFrame is null)
                    throw new InvalidOperationException("Icon contains no frames.");

                largestFrame.Freeze();
                return largestFrame;
            }
            catch (Exception ex)
            {
                if (!handleException)
                    throw;

                App.Logger.WriteException("IconEx::GetImageSource", ex);
                Frontend.ShowMessageBox(string.Format(Strings.Dialog_IconLoadFailed, ex.Message));
                return BootstrapperIcon.IconBloxstrap.GetIcon().GetImageSource(false);
            }
        }
    }
}
