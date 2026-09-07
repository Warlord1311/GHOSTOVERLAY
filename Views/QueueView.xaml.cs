using System.Windows.Controls;
using System.Windows.Input;
using GhostOverlay.Windows.ViewModels;

namespace GhostOverlay.Windows.Views
{
    public partial class QueueView : UserControl
    {
        public QueueView()
        {
            InitializeComponent();
        }

        private void ChatInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && !Keyboard.IsKeyDown(Key.LeftShift) && !Keyboard.IsKeyDown(Key.RightShift))
            {
                e.Handled = true;
                if (DataContext is QueueViewModel vm)
                {
                    _ = vm.SendMessageAsync();
                }
            }
        }
    }
}
