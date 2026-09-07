using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shapes;
using GhostOverlay.Windows.Services;
using GhostOverlay.Windows.ViewModels;

namespace GhostOverlay.Windows.Views
{
    public partial class SnippingOverlayWindow : Window
    {
        private System.Windows.Point _startPoint;
        private bool _isDragging = false;
        private readonly IScreenCaptureService _screenCaptureService;
        private readonly IOcrService _ocrService;
        private readonly MainViewModel _mainVM;

        public SnippingOverlayWindow(MainViewModel mainVM, IScreenCaptureService screenCaptureService, IOcrService ocrService)
        {
            InitializeComponent();
            _mainVM = mainVM;
            _screenCaptureService = screenCaptureService;
            _ocrService = ocrService;
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                _startPoint = e.GetPosition(SelectionCanvas);
                _isDragging = true;

                Canvas.SetLeft(SelectionRect, _startPoint.X);
                Canvas.SetTop(SelectionRect, _startPoint.Y);
                SelectionRect.Width = 0;
                SelectionRect.Height = 0;
                SelectionRect.Visibility = Visibility.Visible;
            }
        }

        private void Window_MouseMove(object sender, MouseEventArgs e)
        {
            if (_isDragging)
            {
                var currentPoint = e.GetPosition(SelectionCanvas);

                double x = Math.Min(_startPoint.X, currentPoint.X);
                double y = Math.Min(_startPoint.Y, currentPoint.Y);
                double w = Math.Abs(currentPoint.X - _startPoint.X);
                double h = Math.Abs(currentPoint.Y - _startPoint.Y);

                Canvas.SetLeft(SelectionRect, x);
                Canvas.SetTop(SelectionRect, y);
                SelectionRect.Width = w;
                SelectionRect.Height = h;
            }
        }

        private async void Window_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (_isDragging)
            {
                _isDragging = false;
                SelectionRect.Visibility = Visibility.Collapsed;

                double x = Canvas.GetLeft(SelectionRect);
                double y = Canvas.GetTop(SelectionRect);
                double w = SelectionRect.Width;
                double h = SelectionRect.Height;

                if (w > 10 && h > 10)
                {
                    Hide();

                    var rect = new System.Drawing.Rectangle((int)x, (int)y, (int)w, (int)h);
                    var item = await _screenCaptureService.CaptureRegionAsync(rect, isExtra: false);

                    _mainVM.QueueVM.Screenshots.Clear();
                    foreach (var s in _screenCaptureService.ScreenshotQueue)
                    {
                        _mainVM.QueueVM.Screenshots.Add(s);
                    }

                    string ocrText = await _ocrService.ExtractTextFromImageAsync(item.FilePath);
                    if (!string.IsNullOrWhiteSpace(ocrText))
                    {
                        _mainVM.QueueVM.IsChatOpen = true;
                        _mainVM.QueueVM.ChatInput = string.IsNullOrWhiteSpace(_mainVM.QueueVM.ChatInput) 
                            ? ocrText 
                            : $"{_mainVM.QueueVM.ChatInput}\n{ocrText}";
                        _mainVM.QueueVM.ShowToast("Snip Complete", $"Extracted {ocrText.Length} chars.", "Success");
                    }
                    else
                    {
                        _mainVM.QueueVM.ShowToast("Snip Captured", "Screenshot saved to queue.", "Neutral");
                    }

                    Close();
                }
                else
                {
                    Close();
                }
            }
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Close();
            }
        }
    }
}
