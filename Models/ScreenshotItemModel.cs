using System;
using System.IO;
using System.Windows.Media.Imaging;

namespace GhostOverlay.Windows.Models
{
    public class ScreenshotItemModel
    {
        public string FilePath { get; set; } = string.Empty;
        public string PreviewBase64 { get; set; } = string.Empty;
        public BitmapImage? ImageSource { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public bool IsExtra { get; set; } = false;

        public static BitmapImage Base64ToBitmapImage(string base64)
        {
            byte[] binaryData = Convert.FromBase64String(base64);
            var bi = new BitmapImage();
            bi.BeginInit();
            bi.StreamSource = new MemoryStream(binaryData);
            bi.CacheOption = BitmapCacheOption.OnLoad;
            bi.EndInit();
            bi.Freeze();
            return bi;
        }
    }
}
