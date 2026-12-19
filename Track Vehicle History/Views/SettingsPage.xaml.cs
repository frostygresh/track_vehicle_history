using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using Track_Vehicle_History.Controls;
using Track_Vehicle_History.Models;
using Track_Vehicle_History.Services;
using Track_Vehicle_History.State;
using Windows.ApplicationModel;

namespace Track_Vehicle_History.Views
{
    /// <summary>
    /// Application preferences page allowing users to switch themes, configure distance units and PDF auto-open
    /// behavior, inspect local storage and attachment disk usage, load sample data, or reset the garage.
    /// </summary>
    public sealed partial class SettingsPage : Page
    {
        private GarageStore Store => App.Garage;
        private bool _isInitializing;

        /// <summary>Initializes the Settings page and populates static theme and unit dropdown choices.</summary>
        public SettingsPage()
        {
            InitializeComponent();
            ThemeCombo.ItemsSource = new List<string> { "System Default", "Light", "Dark" };
            UnitCombo.ItemsSource = new List<string> { "Miles (mi)", "Kilometers (km)" };
            string versionDisplay = GetAppVersionDisplay();
            HeaderVersionText.Text = $"Version {versionDisplay.TrimStart('v')}";
            AppVersionText.Text = versionDisplay;
        }

        /// <summary>
        /// Resolves the published application version string for display in the About card.
        /// Uses the MSIX package version when running packaged, falling back to assembly metadata when unpackaged.
        /// </summary>
        private static string GetAppVersionDisplay()
        {
            try
            {
                PackageVersion v = Package.Current.Id.Version;
                return v.Revision > 0
                    ? $"v{v.Major}.{v.Minor}.{v.Build}.{v.Revision}"
                    : $"v{v.Major}.{v.Minor}.{v.Build}";
            }
            catch
            {
                Assembly assembly = Assembly.GetExecutingAssembly();
                string? infoVersion = assembly
                    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
                    ?.InformationalVersion;

                if (!string.IsNullOrWhiteSpace(infoVersion))
                {
                    int plusIndex = infoVersion.IndexOf('+');
                    string clean = plusIndex >= 0 ? infoVersion[..plusIndex] : infoVersion;
                    return $"v{clean}";
                }

                Version? asmVersion = assembly.GetName().Version;
                if (asmVersion is not null)
                {
                    return asmVersion.Revision > 0
                        ? $"v{asmVersion.Major}.{asmVersion.Minor}.{asmVersion.Build}.{asmVersion.Revision}"
                        : $"v{asmVersion.Major}.{asmVersion.Minor}.{asmVersion.Build}";
                }

                return "v1.0.0";
            }
        }

        /// <summary>Refreshes displayed preferences and storage statistics whenever the user navigates to Settings.</summary>
        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            LoadCurrentSettings();
        }

        /// <summary>
        /// Synchronizes all controls with <see cref="GarageStore.Settings"/> and computes current attachment storage metrics.
        /// Suppresses control change events during initial population.
        /// </summary>
        private void LoadCurrentSettings()
        {
            _isInitializing = true;
            try
            {
                AppSettings s = Store.Settings;
                ThemeCombo.SelectedIndex = s.Theme switch
                {
                    AppThemePreference.Light => 1,
                    AppThemePreference.Dark => 2,
                    _ => 0
                };
                UnitCombo.SelectedIndex = s.DistanceUnit == DistanceUnit.Kilometers ? 1 : 0;
                OpenPdfToggle.IsOn = s.OpenPdfAfterExport;
                DataPathText.Text = Store.DataFilePath;

                // Display managed attachment file count and formatted total disk footprint.
                var (attCount, attBytes) = Store.AttachmentStorage.GetStorageStats();
                string sizeStr = attBytes < 1024 * 1024
                    ? $"{attBytes / 1024.0:F1} KB"
                    : $"{attBytes / (1024.0 * 1024.0):F2} MB";
                AttachmentsStatsText.Text = $"Stored attachments: {attCount:N0} {(attCount == 1 ? "file" : "files")} ({sizeStr})";
            }
            finally
            {
                _isInitializing = false;
            }
        }

        /// <summary>Persists the selected theme and applies it immediately to the main window.</summary>
        private async void ThemeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;

            AppSettings updated = CloneCurrentSettings();
            updated.Theme = ThemeCombo.SelectedIndex switch
            {
                1 => AppThemePreference.Light,
                2 => AppThemePreference.Dark,
                _ => AppThemePreference.System
            };

            await Store.SaveSettingsAsync(updated);
            App.MainAppWindow?.ApplyTheme(updated.Theme);
        }

        /// <summary>Persists the chosen distance unit (<c>Miles</c> or <c>Kilometers</c>) and triggers UI re-formatting.</summary>
        private async void UnitCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;

            AppSettings updated = CloneCurrentSettings();
            updated.DistanceUnit = UnitCombo.SelectedIndex == 1 ? DistanceUnit.Kilometers : DistanceUnit.Miles;
            await Store.SaveSettingsAsync(updated);
            Store.Notify("Distance Unit Updated", $"Switched distance display to {updated.DistanceUnitLabel}.", InfoBarSeverity.Informational);
        }

        /// <summary>Persists the toggle controlling whether newly exported PDFs launch automatically.</summary>
        private async void OpenPdfToggle_Toggled(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;

            AppSettings updated = CloneCurrentSettings();
            updated.OpenPdfAfterExport = OpenPdfToggle.IsOn;
            await Store.SaveSettingsAsync(updated);
        }

        /// <summary>Creates a mutable copy of the active <see cref="AppSettings"/> before applying a single change.</summary>
        private AppSettings CloneCurrentSettings()
        {
            return new AppSettings
            {
                Theme = Store.Settings.Theme,
                DistanceUnit = Store.Settings.DistanceUnit,
                OpenPdfAfterExport = Store.Settings.OpenPdfAfterExport,
                HasAcceptedLicense = Store.Settings.HasAcceptedLicense,
                AcceptedLicenseAt = Store.Settings.AcceptedLicenseAt
            };
        }

        /// <summary>Displays the full GNU GPL v3.0 license notice in read-only mode.</summary>
        private async void ViewLicense_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new LicenseAgreementDialog(requireAcceptance: false)
            {
                XamlRoot = XamlRoot
            };
            await dialog.ShowAsync();
        }

        /// <summary>Opens the application's local data directory (housing history JSON, settings, reports, and attachments).</summary>
        private void OpenDataFolder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo(AppStoragePaths.DataDirectory) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Store.Notify("Could Not Open Folder", ex.Message, InfoBarSeverity.Error);
            }
        }

        /// <summary>Loads sample vehicles into the garage so the user can test features with realistic data.</summary>
        private async void LoadSampleData_Click(object sender, RoutedEventArgs e)
        {
            await Store.LoadSampleDataAsync();
        }

        /// <summary>Prompts for confirmation and permanently removes all vehicles, maintenance history, and stored attachments.</summary>
        private async void ClearAllData_Click(object sender, RoutedEventArgs e)
        {
            var confirm = new ContentDialog
            {
                Title = "Clear All Garage Data?",
                Content = $"This will permanently remove all {Store.Vehicles.Count} vehicles and all maintenance history. Consider exporting a JSON backup first.",
                PrimaryButtonText = "Clear Everything",
                CloseButtonText = "Cancel",
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = XamlRoot
            };

            if (await confirm.ShowAsync() == ContentDialogResult.Primary)
            {
                await Store.ClearAllDataAsync();
                LoadCurrentSettings();
            }
        }
    }
}
