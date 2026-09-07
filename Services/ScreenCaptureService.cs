using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GhostOverlay.Windows.Interop;
using GhostOverlay.Windows.Models;

namespace GhostOverlay.Windows.Services
{
    public class ScreenCaptureService : IScreenCaptureService
    {
        private const int MaxScreenshots = 5;
        private readonly string _screenshotDir;
        private readonly string _extraScreenshotDir;

        public List<ScreenshotItemModel> ScreenshotQueue { get; } = new();
        public List<ScreenshotItemModel> ExtraScreenshotQueue { get; } = new();

        public ScreenCaptureService()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string baseDir = Path.Combine(appData, "GhostOverlay");
            _screenshotDir = Path.Combine(baseDir, "screenshots");
            _extraScreenshotDir = Path.Combine(baseDir, "extra_screenshots");

            Directory.CreateDirectory(_screenshotDir);
            Directory.CreateDirectory(_extraScreenshotDir);
        }

        public async Task<ScreenshotItemModel> CaptureScreenAsync(bool isExtra = false, Action? onBeforeCapture = null, Action? onAfterCapture = null)
        {
            onBeforeCapture?.Invoke();
            await Task.Delay(250); // Allow window hide animation / flush

            try
            {
                int screenWidth = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
                int screenHeight = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN);

                if (screenWidth <= 0) screenWidth = 1920;
                if (screenHeight <= 0) screenHeight = 1080;

                string targetDir = isExtra ? _extraScreenshotDir : _screenshotDir;
                string fileName = $"{Guid.NewGuid()}.png";
                string filePath = Path.Combine(targetDir, fileName);

                using (var bitmap = new Bitmap(screenWidth, screenHeight, PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(bitmap))
                    {
                        g.CopyFromScreen(0, 0, 0, 0, new Size(screenWidth, screenHeight), CopyPixelOperation.SourceCopy);
                    }

                    bitmap.Save(filePath, ImageFormat.Png);
                }

                string base64 = GenerateThumbnailBase64(filePath);
                var item = new ScreenshotItemModel
                {
                    FilePath = filePath,
                    PreviewBase64 = base64,
                    ImageSource = ScreenshotItemModel.Base64ToBitmapImage(base64),
                    Timestamp = DateTime.Now,
                    IsExtra = isExtra
                };

                var queue = isExtra ? ExtraScreenshotQueue : ScreenshotQueue;
                queue.Add(item);
                ManageQueueSize(queue);

                return item;
            }
            finally
            {
                onAfterCapture?.Invoke();
            }
        }

        public async Task<ScreenshotItemModel> CaptureRegionAsync(Rectangle region, bool isExtra = false)
        {
            await Task.Yield();

            int width = Math.Max(10, region.Width);
            int height = Math.Max(10, region.Height);

            string targetDir = isExtra ? _extraScreenshotDir : _screenshotDir;
            string fileName = $"{Guid.NewGuid()}.png";
            string filePath = Path.Combine(targetDir, fileName);

            using (var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bitmap))
                {
                    g.CopyFromScreen(region.X, region.Y, 0, 0, new Size(width, height), CopyPixelOperation.SourceCopy);
                }

                bitmap.Save(filePath, ImageFormat.Png);
            }

            string base64 = GenerateThumbnailBase64(filePath);
            var item = new ScreenshotItemModel
            {
                FilePath = filePath,
                PreviewBase64 = base64,
                ImageSource = ScreenshotItemModel.Base64ToBitmapImage(base64),
                Timestamp = DateTime.Now,
                IsExtra = isExtra
            };

            var queue = isExtra ? ExtraScreenshotQueue : ScreenshotQueue;
            queue.Add(item);
            ManageQueueSize(queue);

            return item;
        }

        public Task<bool> DeleteScreenshotAsync(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                ScreenshotQueue.RemoveAll(x => x.FilePath.Equals(path, StringComparison.OrdinalIgnoreCase));
                ExtraScreenshotQueue.RemoveAll(x => x.FilePath.Equals(path, StringComparison.OrdinalIgnoreCase));

                return Task.FromResult(true);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[GhostOverlay] Error deleting screenshot: {ex.Message}");
                return Task.FromResult(false);
            }
        }

        public void ClearQueues()
        {
            ClearDirectory(_screenshotDir);
            ClearDirectory(_extraScreenshotDir);
            ScreenshotQueue.Clear();
            ExtraScreenshotQueue.Clear();
        }

        public string GetImageBase64(string filePath)
        {
            if (!File.Exists(filePath)) return string.Empty;
            byte[] bytes = File.ReadAllBytes(filePath);
            return Convert.ToBase64String(bytes);
        }

        private string GenerateThumbnailBase64(string filePath)
        {
            try
            {
                using var original = Image.FromFile(filePath);
                int targetWidth = 320;
                int targetHeight = (int)((double)original.Height / original.Width * targetWidth);
                if (targetHeight <= 0) targetHeight = 180;

                using var thumbnail = new Bitmap(targetWidth, targetHeight);
                using (var g = Graphics.FromImage(thumbnail))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(original, 0, 0, targetWidth, targetHeight);
                }

                using var ms = new MemoryStream();
                thumbnail.Save(ms, ImageFormat.Jpeg);
                return Convert.ToBase64String(ms.ToArray());
            }
            catch
            {
                byte[] bytes = File.ReadAllBytes(filePath);
                return Convert.ToBase64String(bytes);
            }
        }

        private void ManageQueueSize(List<ScreenshotItemModel> queue)
        {
            while (queue.Count > MaxScreenshots)
            {
                var oldest = queue[0];
                queue.RemoveAt(0);
                try
                {
                    if (File.Exists(oldest.FilePath)) File.Delete(oldest.FilePath);
                }
                catch { }
            }
        }

        private void ClearDirectory(string dir)
        {
            if (!Directory.Exists(dir)) return;
            foreach (var file in Directory.GetFiles(dir))
            {
                try
                {
                    File.Delete(file);
                }
                catch { }
            }
        }
    }
}
