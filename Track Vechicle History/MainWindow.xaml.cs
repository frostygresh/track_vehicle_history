using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Track_Vechicle_History.Controls;
using Track_Vechicle_History.Models;
using Track_Vechicle_History.Services;
using Track_Vechicle_History.State;
using Track_Vechicle_History.Views;
using Windows.Graphics;
using Windows.UI;

namespace Track_Vechicle_History
{
    /// <summary>
    /// Top-level WinUI 3 application shell providing the custom Mica title bar, left <see cref="NavigationView"/>,
    /// live reminder badge, theme management, and global floating <see cref="InfoBar"/> notifications.
    /// </summary>
    public sealed partial class MainWindow : Window
    {
        private CancellationTokenSource? _toastDismissCts;
        private bool _suppressNavSelection;

        /// <summary>
        /// Initializes the window chrome, wires global store events, and begins asynchronous startup loading.
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();

            // Replace the legacy Win32 caption bar with our XAML AppTitleBar while keeping native window controls.
            ExtendsContentIntoTitleBar = true;
            SetTitleBar(AppTitleBar);
            ConfigureWindowSize();

            App.Garage.DataChanged += Garage_DataChanged;
            App.Garage.StatusNotification += Garage_StatusNotification;
            RootGrid.ActualThemeChanged += RootGrid_ActualThemeChanged;

            _ = InitializeAppAsync();
        }

        /// <summary>
        /// Applies the custom multi-resolution <c>.ico</c> window icon, sets a comfortable initial desktop size,
        /// and makes title-bar caption buttons transparent over the Mica surface.
        /// </summary>
        private void ConfigureWindowSize()
        {
            try
            {
                string iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
                if (File.Exists(iconPath))
                {
                    AppWindow.SetIcon(iconPath);
                }

                AppWindow.Resize(new SizeInt32(1240, 820));
                if (AppWindowTitleBar.IsCustomizationSupported())
                {
                    AppWindow.TitleBar.ButtonBackgroundColor = Colors.Transparent;
                    AppWindow.TitleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
                }
            }
            catch
            {
                // Ignore windowing customization failures on hosts that do not support AppWindow APIs.
            }
        }

        /// <summary>
        /// Loads persisted settings and vehicle history, applies the saved theme, updates the reminder badge,
        /// navigates to the initial Dashboard view, and ensures the GPL v3.0 license has been accepted.
        /// </summary>
        private async Task InitializeAppAsync()
        {
            await App.Garage.InitializeAsync();
            ApplyTheme(App.Garage.Settings.Theme);
            UpdateReminderBadge();
            NavigateToSection("dashboard");

            await EnsureLicenseAcceptedAsync();
        }

        /// <summary>
        /// Ensures the user has accepted the GNU GPL v3.0 license before using the app.
        /// Waits until <c>RootGrid.XamlRoot</c> is ready, presents <see cref="LicenseAgreementDialog"/>
        /// on first run if not already accepted during installation, and exits cleanly if declined.
        /// </summary>
        private async Task EnsureLicenseAcceptedAsync()
        {
            if (LicenseService.IsLicenseAccepted(App.Garage.Settings))
            {
                return;
            }

            // Wait for the visual tree to attach so XamlRoot is available for showing ContentDialog.
            if (RootGrid.XamlRoot is null)
            {
                var loadedTcs = new TaskCompletionSource();
                void OnLoaded(object sender, RoutedEventArgs args)
                {
                    RootGrid.Loaded -= OnLoaded;
                    loadedTcs.TrySetResult();
                }

                RootGrid.Loaded += OnLoaded;
                await loadedTcs.Task;
            }

            var licenseDialog = new LicenseAgreementDialog(requireAcceptance: true)
            {
                XamlRoot = RootGrid.XamlRoot
            };

            ContentDialogResult result = await licenseDialog.ShowAsync();
            if (result != ContentDialogResult.Primary)
            {
                Application.Current.Exit();
                return;
            }

            AppSettings updated = new()
            {
                Theme = App.Garage.Settings.Theme,
                DistanceUnit = App.Garage.Settings.DistanceUnit,
                OpenPdfAfterExport = App.Garage.Settings.OpenPdfAfterExport,
                HasAcceptedLicense = true,
                AcceptedLicenseAt = DateTimeOffset.Now
            };
            await App.Garage.SaveSettingsAsync(updated);
        }

        /// <summary>
        /// Applies the chosen theme preference live to the window tree and synchronizes title-bar caption colors.
        /// </summary>
        /// <param name="preference">The theme mode to apply (<c>System</c>, <c>Light</c>, or <c>Dark</c>).</param>
        public void ApplyTheme(AppThemePreference preference)
        {
            RootGrid.RequestedTheme = preference switch
            {
                AppThemePreference.Light => ElementTheme.Light,
                AppThemePreference.Dark => ElementTheme.Dark,
                _ => ElementTheme.Default
            };

            UpdateTitleBarCaptionColors();
        }

        /// <summary>Keeps caption button contrast legible when the OS light/dark theme changes dynamically.</summary>
        private void RootGrid_ActualThemeChanged(FrameworkElement sender, object args)
        {
            UpdateTitleBarCaptionColors();
        }

        /// <summary>
        /// Updates the minimize/maximize/close title-bar button foreground and hover brushes to match the active theme.
        /// </summary>
        private void UpdateTitleBarCaptionColors()
        {
            try
            {
                if (!AppWindowTitleBar.IsCustomizationSupported())
                {
                    return;
                }

                bool isDark = RootGrid.ActualTheme == ElementTheme.Dark;
                AppWindowTitleBar titleBar = AppWindow.TitleBar;
                titleBar.ButtonForegroundColor = isDark ? Colors.White : Color.FromArgb(255, 24, 24, 27);
                titleBar.ButtonHoverForegroundColor = isDark ? Colors.White : Colors.Black;
                titleBar.ButtonHoverBackgroundColor = isDark
                    ? Color.FromArgb(24, 255, 255, 255)
                    : Color.FromArgb(18, 0, 0, 0);
                titleBar.ButtonPressedBackgroundColor = isDark
                    ? Color.FromArgb(36, 255, 255, 255)
                    : Color.FromArgb(28, 0, 0, 0);
            }
            catch
            {
                // Ignore caption button styling failures on unsupported Windows builds.
            }
        }

        /// <summary>
        /// Programmatically selects a navigation section in the left pane and navigates the content <see cref="Frame"/>.
        /// </summary>
        /// <param name="sectionTag">Target route tag (<c>"dashboard"</c>, <c>"maintenance"</c>, <c>"reminders"</c>, <c>"reports"</c>, or <c>"settings"</c>).</param>
        /// <param name="parameter">Optional navigation parameter (such as a <see cref="Vehicle"/> to focus).</param>
        public void NavigateToSection(string sectionTag, object? parameter = null)
        {
            // Suppress NavigationView.SelectionChanged while updating selection programmatically to avoid double navigation.
            _suppressNavSelection = true;
            try
            {
                if (string.Equals(sectionTag, "settings", StringComparison.OrdinalIgnoreCase))
                {
                    NavView.SelectedItem = NavView.SettingsItem;
                }
                else
                {
                    NavigationViewItem? item = NavView.MenuItems
                        .OfType<NavigationViewItem>()
                        .FirstOrDefault(i => string.Equals(i.Tag as string, sectionTag, StringComparison.OrdinalIgnoreCase));

                    if (item is not null)
                    {
                        NavView.SelectedItem = item;
                    }
                }
            }
            finally
            {
                _suppressNavSelection = false;
            }

            NavigateFrame(sectionTag, parameter);
        }

        /// <summary>Handles user clicks on left-pane <see cref="NavigationView"/> items.</summary>
        private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
        {
            if (_suppressNavSelection)
            {
                return;
            }

            if (args.IsSettingsSelected)
            {
                NavigateFrame("settings", null);
                return;
            }

            if (args.SelectedItem is NavigationViewItem { Tag: string tag })
            {
                NavigateFrame(tag, null);
            }
        }

        /// <summary>Resolves a section tag to its WinUI <see cref="Page"/> type and navigates <c>ContentFrame</c>.</summary>
        private void NavigateFrame(string tag, object? parameter)
        {
            Type pageType = tag.ToLowerInvariant() switch
            {
                "dashboard" => typeof(DashboardPage),
                "maintenance" => typeof(MaintenanceLogPage),
                "reminders" => typeof(RemindersPage),
                "reports" => typeof(ReportsPage),
                "settings" => typeof(SettingsPage),
                _ => typeof(DashboardPage)
            };

            ContentFrame.Navigate(pageType, parameter);
        }

        /// <summary>Refreshes the sidebar reminder alert count on the UI thread whenever garage data changes.</summary>
        private void Garage_DataChanged(object? sender, EventArgs e)
        {
            DispatcherQueue.TryEnqueue(UpdateReminderBadge);
        }

        /// <summary>
        /// Shows the count of overdue and due-soon reminders on the Reminders navigation item's <see cref="InfoBadge"/>.
        /// </summary>
        private void UpdateReminderBadge()
        {
            var reminders = App.Garage.GetActiveReminders();
            int urgentCount = reminders.Count(r => r.Urgency != ReminderUrgency.Scheduled);

            if (urgentCount > 0)
            {
                RemindersBadge.Value = urgentCount;
                RemindersBadge.Visibility = Visibility.Visible;
            }
            else
            {
                RemindersBadge.Visibility = Visibility.Collapsed;
            }
        }

        /// <summary>Marshals store notifications onto the UI thread for display in <c>GlobalInfoBar</c>.</summary>
        private void Garage_StatusNotification(object? sender, StatusMessageEventArgs e)
        {
            DispatcherQueue.TryEnqueue(() => ShowToast(e.Title, e.Message, e.Severity));
        }

        /// <summary>
        /// Displays a floating status toast and automatically hides non-error notifications after 4.5 seconds.
        /// Cancels any previous auto-dismiss timer when a newer notification arrives.
        /// </summary>
        private async void ShowToast(string title, string message, InfoBarSeverity severity)
        {
            _toastDismissCts?.Cancel();
            _toastDismissCts = new CancellationTokenSource();
            CancellationToken token = _toastDismissCts.Token;

            GlobalInfoBar.Title = title;
            GlobalInfoBar.Message = message;
            GlobalInfoBar.Severity = severity;
            GlobalInfoBar.IsOpen = true;

            // Keep errors visible until explicitly dismissed by the user.
            if (severity != InfoBarSeverity.Error)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(4.5), token);
                    if (!token.IsCancellationRequested)
                    {
                        GlobalInfoBar.IsOpen = false;
                    }
                }
                catch (TaskCanceledException)
                {
                    // Superseded by a newer toast notification.
                }
            }
        }
    }
}
