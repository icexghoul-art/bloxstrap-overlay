using System.Windows;
using System.Windows.Threading;
using Bloxstrap.UI.ViewModels.Overlay;

namespace Bloxstrap.UI.Elements.Overlay
{
    /// <summary>
    /// Interaction logic for GameOverlay.xaml
    /// </summary>
    public partial class GameOverlay : Window
    {
        private readonly GameOverlayViewModel _viewModel;
        private readonly DispatcherTimer _timer;

        public GameOverlay()
        {
            InitializeComponent();
            
            _viewModel = new GameOverlayViewModel();
            DataContext = _viewModel;
            
            // Timer to update session time every second
            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _timer.Tick += (s, e) => _viewModel.UpdateSessionTime();
            _timer.Start();
            
            // Make window click-through
            this.SourceInitialized += GameOverlay_SourceInitialized;
        }

        private void GameOverlay_SourceInitialized(object? sender, EventArgs e)
        {
            // Remove window from Alt+Tab and make it click-through (WS_EX_TRANSPARENT)
            var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            int extendedStyle = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
            NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE, extendedStyle | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_TRANSPARENT);
        }

        public void UpdateActivityData(Integrations.ActivityWatcher? activityWatcher)
        {
            if (activityWatcher == null)
                return;
                
            _viewModel.UpdateFromActivityData(activityWatcher.Data);
        }

        public new void Show()
        {
            base.Show();
            _timer.Start();
            App.Logger.WriteLine("GameOverlay::Show", "Overlay displayed");
        }

        public new void Hide()
        {
            base.Hide();
            _timer.Stop();
            App.Logger.WriteLine("GameOverlay::Hide", "Overlay hidden");
        }

        protected override void OnClosed(EventArgs e)
        {
            _timer.Stop();
            base.OnClosed(e);
        }

        private static class NativeMethods
        {
            public const int GWL_EXSTYLE = -20;
            public const int WS_EX_TOOLWINDOW = 0x00000080;
            public const int WS_EX_TRANSPARENT = 0x00000020;

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
        }
    }
}
