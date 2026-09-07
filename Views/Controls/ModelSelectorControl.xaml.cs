using System.Windows;
using System.Windows.Controls;
using GhostOverlay.Windows.Models;
using GhostOverlay.Windows.ViewModels;

namespace GhostOverlay.Windows.Views.Controls
{
    public partial class ModelSelectorControl : UserControl
    {
        public ModelSelectorControl()
        {
            InitializeComponent();
        }

        private void Ollama_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is QueueViewModel vm)
            {
                vm.SelectedProvider = LlmProvider.Ollama;
                OllamaPanel.Visibility = Visibility.Visible;
                GeminiPanel.Visibility = Visibility.Collapsed;
            }
        }

        private void Gemini_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is QueueViewModel vm)
            {
                vm.SelectedProvider = LlmProvider.Gemini;
                OllamaPanel.Visibility = Visibility.Collapsed;
                GeminiPanel.Visibility = Visibility.Visible;
            }
        }

        private void GeminiApiKeyBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is QueueViewModel vm && sender is PasswordBox pb)
            {
                vm.GeminiApiKey = pb.Password;
            }
        }
    }
}
