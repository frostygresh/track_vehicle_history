using Microsoft.UI.Xaml;
using Track_Vechicle_History.State;

namespace Track_Vechicle_History
{
    /// <summary>
    /// WinUI 3 application entry point hosting the shared <see cref="GarageStore"/> singleton
    /// and the primary <see cref="MainWindow"/> reference.
    /// </summary>
    public partial class App : Application
    {
        /// <summary>
        /// Gets the single shared application state store accessed by all pages and dialogs.
        /// </summary>
        public static GarageStore Garage { get; } = new();

        /// <summary>
        /// Gets the active main window instance, used for cross-page navigation, theme updates,
        /// and Win32 HWND interop with native file pickers.
        /// </summary>
        public static MainWindow? MainAppWindow { get; private set; }

        /// <summary>
        /// Initializes XAML application resources.
        /// </summary>
        public App()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Creates and activates the main application window when launched.
        /// </summary>
        /// <param name="args">Launch activation details provided by Windows.</param>
        protected override void OnLaunched(LaunchActivatedEventArgs args)
        {
            MainAppWindow = new MainWindow();
            MainAppWindow.Activate();
        }
    }
}
