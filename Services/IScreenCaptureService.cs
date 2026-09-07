using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using GhostOverlay.Windows.Models;

namespace GhostOverlay.Windows.Services
{
    public interface IScreenCaptureService
    {
        List<ScreenshotItemModel> ScreenshotQueue { get; }
        List<ScreenshotItemModel> ExtraScreenshotQueue { get; }

        Task<ScreenshotItemModel> CaptureScreenAsync(bool isExtra = false, Action? onBeforeCapture = null, Action? onAfterCapture = null);
        Task<ScreenshotItemModel> CaptureRegionAsync(Rectangle region, bool isExtra = false);
        Task<bool> DeleteScreenshotAsync(string path);
        void ClearQueues();
        string GetImageBase64(string filePath);
    }
}
