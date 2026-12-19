using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Track_Vechicle_History.Models;
using Track_Vechicle_History.Services;
using Track_Vechicle_History.State;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace Track_Vechicle_History.Views
{
    /// <summary>
    /// Reports &amp; Data Management page hosting the PDF Report Studio (Single Vehicle or Full Fleet),
    /// CSV spreadsheet exporter, and JSON backup/restore workflows.
    /// </summary>
    public sealed partial class ReportsPage : Page
    {
        private GarageStore Store => App.Garage;

        /// <summary>Initializes the page and configures available PDF report scope modes.</summary>
        public ReportsPage()
        {
            InitializeComponent();
            ReportScopeCombo.ItemsSource = new List<string>
            {
                "Single Vehicle Report",
                "Full Fleet Summary"
            };
            ReportScopeCombo.SelectedIndex = 0;
        }

        /// <summary>Subscribes to garage data changes and binds available vehicles on navigation.</summary>
        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            Store.DataChanged += Store_DataChanged;
            RefreshVehicles();
        }

        /// <summary>Unsubscribes from garage events when navigating away.</summary>
        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            base.OnNavigatedFrom(e);
            Store.DataChanged -= Store_DataChanged;
        }

        /// <summary>Marshals store updates onto the UI thread.</summary>
        private void Store_DataChanged(object? sender, EventArgs e)
        {
            DispatcherQueue.TryEnqueue(RefreshVehicles);
        }

        /// <summary>Refreshes the vehicle picker and enables/disables export actions based on whether vehicles exist.</summary>
        private void RefreshVehicles()
        {
            var list = Store.Vehicles.ToList();
            ReportVehicleCombo.ItemsSource = list;

            bool hasVehicles = list.Count > 0;
            if (hasVehicles)
            {
                Vehicle preferred = Store.SelectedVehicle is not null && list.Contains(Store.SelectedVehicle)
                    ? Store.SelectedVehicle
                    : list[0];
                ReportVehicleCombo.SelectedItem = preferred;
            }
            else
            {
                ReportVehicleCombo.SelectedIndex = -1;
            }

            SavePdfAsButton.IsEnabled = hasVehicles;
            QuickSavePdfButton.IsEnabled = hasVehicles;
            ExportSelectedCsvBtn.IsEnabled = hasVehicles;
            ExportAllCsvBtn.IsEnabled = hasVehicles;
            BackupJsonBtn.IsEnabled = hasVehicles;

            UpdateScopeUI();
        }

        /// <summary>Toggles single-vehicle-only report controls when the user switches report scope.</summary>
        private void ReportScopeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateScopeUI();
        }

        /// <summary>Enables vehicle selection and single-vehicle section checkboxes only in Single Vehicle mode.</summary>
        private void UpdateScopeUI()
        {
            bool singleVehicle = ReportScopeCombo.SelectedIndex == 0;
            ReportVehicleCombo.IsEnabled = singleVehicle && Store.Vehicles.Count > 0;
            IncludeSpecsCheck.IsEnabled = singleVehicle;
            IncludeBreakdownCheck.IsEnabled = singleVehicle;
            IncludeRemindersCheck.IsEnabled = singleVehicle;
        }

        /// <summary>Clears both optional report date-range pickers.</summary>
        private void ClearDatesButton_Click(object sender, RoutedEventArgs e)
        {
            StartDatePicker.Date = null;
            EndDatePicker.Date = null;
        }

        /// <summary>Collects the current UI toggles, date filters, and active distance unit into a <see cref="ReportOptions"/> instance.</summary>
        private ReportOptions BuildOptions()
        {
            return new ReportOptions
            {
                IncludeVehicleSpecs = IncludeSpecsCheck.IsChecked == true,
                IncludeCostSummary = IncludeKpisCheck.IsChecked == true,
                IncludeCategoryBreakdown = IncludeBreakdownCheck.IsChecked == true,
                IncludeNotesAndParts = IncludeNotesCheck.IsChecked == true,
                IncludeUpcomingReminders = IncludeRemindersCheck.IsChecked == true,
                StartDate = StartDatePicker.Date,
                EndDate = EndDatePicker.Date,
                DistanceUnit = Store.Settings.DistanceUnit
            };
        }

        /// <summary>Prompts for a target PDF path via native <see cref="FileSavePicker"/> and generates the configured report.</summary>
        private async void SavePdfAsButton_Click(object sender, RoutedEventArgs e)
        {
            if (App.MainAppWindow is null || Store.Vehicles.Count == 0) return;

            bool singleVehicle = ReportScopeCombo.SelectedIndex == 0;
            Vehicle? vehicle = ReportVehicleCombo.SelectedItem as Vehicle;
            if (singleVehicle && vehicle is null)
            {
                Store.Notify("Select a Vehicle", "Choose a vehicle for the single-vehicle PDF report.", InfoBarSeverity.Warning);
                return;
            }

            try
            {
                string defaultBaseName = singleVehicle ? vehicle!.DisplayName : "Fleet-Maintenance-Summary";
                var picker = new FileSavePicker
                {
                    SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                    SuggestedFileName = VehicleReportGenerator.BuildDefaultFileName(defaultBaseName)
                };
                picker.FileTypeChoices.Add("PDF Document", new List<string> { ".pdf" });

                IntPtr hwnd = WindowNative.GetWindowHandle(App.MainAppWindow);
                InitializeWithWindow.Initialize(picker, hwnd);

                StorageFile? file = await picker.PickSaveFileAsync();
                if (file is null) return;

                ReportOptions options = BuildOptions();
                if (singleVehicle)
                {
                    Store.ReportGenerator.GenerateVehicleReportToFile(vehicle!, file.Path, options);
                }
                else
                {
                    Store.ReportGenerator.GenerateFleetReportToFile(Store.Vehicles.ToList(), file.Path, options);
                }

                Store.Notify("PDF Report Ready", $"Saved report to {file.Path}", InfoBarSeverity.Success);
                if (Store.Settings.OpenPdfAfterExport)
                {
                    OpenPath(file.Path);
                }
            }
            catch (Exception ex)
            {
                Store.Notify("PDF Generation Failed", ex.Message, InfoBarSeverity.Error);
            }
        }

        /// <summary>Generates the configured PDF immediately into the app's managed <c>Reports</c> directory.</summary>
        private void QuickSavePdfButton_Click(object sender, RoutedEventArgs e)
        {
            if (Store.Vehicles.Count == 0) return;

            bool singleVehicle = ReportScopeCombo.SelectedIndex == 0;
            Vehicle? vehicle = ReportVehicleCombo.SelectedItem as Vehicle;
            if (singleVehicle && vehicle is null)
            {
                Store.Notify("Select a Vehicle", "Choose a vehicle first.", InfoBarSeverity.Warning);
                return;
            }

            try
            {
                ReportOptions options = BuildOptions();
                string reportsDir = AppStoragePaths.ReportsDirectory;
                string filePath;

                if (singleVehicle)
                {
                    filePath = Store.ReportGenerator.GenerateVehicleReport(vehicle!, reportsDir, options);
                }
                else
                {
                    filePath = System.IO.Path.Combine(reportsDir, VehicleReportGenerator.BuildDefaultFileName("Fleet-Maintenance-Summary"));
                    Store.ReportGenerator.GenerateFleetReportToFile(Store.Vehicles.ToList(), filePath, options);
                }

                Store.Notify("PDF Report Saved", $"Saved to {filePath}", InfoBarSeverity.Success);
                if (Store.Settings.OpenPdfAfterExport)
                {
                    OpenPath(filePath);
                }
            }
            catch (Exception ex)
            {
                Store.Notify("PDF Generation Failed", ex.Message, InfoBarSeverity.Error);
            }
        }

        /// <summary>Opens the local <c>Reports</c> folder in Windows File Explorer.</summary>
        private void OpenReportsFolderButton_Click(object sender, RoutedEventArgs e)
        {
            OpenPath(AppStoragePaths.ReportsDirectory);
        }

        /// <summary>Exports maintenance records for the selected vehicle to CSV.</summary>
        private async void ExportSelectedCsv_Click(object sender, RoutedEventArgs e)
        {
            Vehicle? vehicle = ReportVehicleCombo.SelectedItem as Vehicle ?? Store.Vehicles.FirstOrDefault();
            if (vehicle is null) return;
            await ExportCsvAsync(new[] { vehicle }, $"{vehicle.Name}-history-{DateTime.Now:yyyyMMdd}");
        }

        /// <summary>Exports maintenance records for every vehicle in the garage to a single CSV spreadsheet.</summary>
        private async void ExportAllCsv_Click(object sender, RoutedEventArgs e)
        {
            if (Store.Vehicles.Count == 0) return;
            await ExportCsvAsync(Store.Vehicles.ToList(), $"garage-history-{DateTime.Now:yyyyMMdd}");
        }

        /// <summary>Shared helper that opens a CSV <see cref="FileSavePicker"/> and writes the requested vehicles.</summary>
        private async System.Threading.Tasks.Task ExportCsvAsync(IEnumerable<Vehicle> vehicles, string suggestedName)
        {
            if (App.MainAppWindow is null) return;

            try
            {
                string safe = string.Join("_", suggestedName.Split(System.IO.Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries));
                var picker = new FileSavePicker
                {
                    SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                    SuggestedFileName = safe
                };
                picker.FileTypeChoices.Add("CSV Spreadsheet", new List<string> { ".csv" });

                IntPtr hwnd = WindowNative.GetWindowHandle(App.MainAppWindow);
                InitializeWithWindow.Initialize(picker, hwnd);

                StorageFile? file = await picker.PickSaveFileAsync();
                if (file is null) return;

                await Store.CsvExportService.ExportAsync(vehicles, file.Path, Store.Settings.DistanceUnit);
                Store.Notify("CSV Exported", $"Saved spreadsheet to {file.Path}", InfoBarSeverity.Success);
            }
            catch (Exception ex)
            {
                Store.Notify("CSV Export Failed", ex.Message, InfoBarSeverity.Error);
            }
        }

        /// <summary>Exports a full JSON backup of all garage vehicles and records to a user-selected location.</summary>
        private async void BackupJson_Click(object sender, RoutedEventArgs e)
        {
            if (App.MainAppWindow is null) return;

            try
            {
                var picker = new FileSavePicker
                {
                    SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                    SuggestedFileName = $"vehicle-history-backup-{DateTime.Now:yyyyMMdd}"
                };
                picker.FileTypeChoices.Add("JSON Backup", new List<string> { ".json" });

                IntPtr hwnd = WindowNative.GetWindowHandle(App.MainAppWindow);
                InitializeWithWindow.Initialize(picker, hwnd);

                StorageFile? file = await picker.PickSaveFileAsync();
                if (file is null) return;

                await Store.ExportBackupAsync(file.Path);
            }
            catch (Exception ex)
            {
                Store.Notify("Backup Failed", ex.Message, InfoBarSeverity.Error);
            }
        }

        /// <summary>
        /// Opens a JSON <see cref="FileOpenPicker"/> and imports vehicles, prompting the user to choose
        /// Merge vs. Replace when the garage already contains data.
        /// </summary>
        private async void ImportJson_Click(object sender, RoutedEventArgs e)
        {
            if (App.MainAppWindow is null) return;

            try
            {
                var picker = new FileOpenPicker
                {
                    SuggestedStartLocation = PickerLocationId.DocumentsLibrary
                };
                picker.FileTypeFilter.Add(".json");

                IntPtr hwnd = WindowNative.GetWindowHandle(App.MainAppWindow);
                InitializeWithWindow.Initialize(picker, hwnd);

                StorageFile? file = await picker.PickSingleFileAsync();
                if (file is null) return;

                bool replaceExisting = false;
                if (Store.Vehicles.Count > 0)
                {
                    var dialog = new ContentDialog
                    {
                        Title = "Import Vehicles from Backup",
                        Content = "Would you like to merge the imported vehicles into your existing garage, or replace all current data?",
                        PrimaryButtonText = "Merge with Current",
                        SecondaryButtonText = "Replace All",
                        CloseButtonText = "Cancel",
                        DefaultButton = ContentDialogButton.Primary,
                        XamlRoot = XamlRoot
                    };

                    ContentDialogResult result = await dialog.ShowAsync();
                    if (result == ContentDialogResult.None) return;
                    replaceExisting = result == ContentDialogResult.Secondary;
                }

                await Store.ImportBackupAsync(file.Path, replaceExisting);
            }
            catch (Exception ex)
            {
                Store.Notify("Import Failed", ex.Message, InfoBarSeverity.Error);
            }
        }

        /// <summary>Opens a file or folder path using the default Windows shell handler.</summary>
        private static void OpenPath(string path)
        {
            try
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch
            {
                // Best-effort shell launch.
            }
        }
    }
}
