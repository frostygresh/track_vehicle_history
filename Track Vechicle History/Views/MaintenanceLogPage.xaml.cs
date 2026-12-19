using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Track_Vechicle_History.Controls;
using Track_Vechicle_History.Converters;
using Track_Vechicle_History.Models;
using Track_Vechicle_History.Services;
using Track_Vechicle_History.State;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace Track_Vechicle_History.Views
{
    /// <summary>
    /// Presentation model for a clickable document attachment chip displayed on a maintenance record card.
    /// </summary>
    public sealed class RecordAttachmentChipViewModel
    {
        /// <summary>Gets the parent maintenance record owning this attachment.</summary>
        public required VehicleMaintenanceRecord Record { get; init; }
        /// <summary>Gets the underlying attachment metadata.</summary>
        public required MaintenanceAttachment Attachment { get; init; }
        /// <summary>Gets the chip display text (original filename).</summary>
        public required string DisplayLabel { get; init; }
        /// <summary>Gets the hover tooltip showing filename, size, and interaction hints.</summary>
        public required string TooltipText { get; init; }
        /// <summary>Gets the Segoe Fluent Icons glyph representing the file type.</summary>
        public required string Glyph { get; init; }
        /// <summary>Gets the accent brush for the file-type icon.</summary>
        public required SolidColorBrush AccentBrush { get; init; }
    }

    /// <summary>
    /// Pre-formatted display model bound to each maintenance record card in <see cref="MaintenanceLogPage"/>.
    /// </summary>
    public sealed class MaintenanceRecordItemViewModel
    {
        /// <summary>Gets the backing maintenance record entity.</summary>
        public required VehicleMaintenanceRecord Record { get; init; }
        /// <summary>Gets the resolved category name.</summary>
        public required string Category { get; init; }
        /// <summary>Gets the solid category accent brush.</summary>
        public required SolidColorBrush CategoryBrush { get; init; }
        /// <summary>Gets the translucent category pill background brush.</summary>
        public required SolidColorBrush CategorySoftBrush { get; init; }
        /// <summary>Gets the maintenance performed heading.</summary>
        public required string Title { get; init; }
        /// <summary>Gets the formatted service date.</summary>
        public required string DateText { get; init; }
        /// <summary>Gets the formatted odometer reading with active distance unit.</summary>
        public required string OdometerText { get; init; }
        /// <summary>Gets the service provider/shop name.</summary>
        public required string ProviderText { get; init; }
        /// <summary>Gets whether the service provider badge is visible.</summary>
        public required Visibility ProviderVisibility { get; init; }
        /// <summary>Gets the formatted parts/fluids line.</summary>
        public required string PartsText { get; init; }
        /// <summary>Gets whether the parts/fluids line is visible.</summary>
        public required Visibility PartsVisibility { get; init; }
        /// <summary>Gets the notes text.</summary>
        public required string NotesText { get; init; }
        /// <summary>Gets whether the notes text is visible.</summary>
        public required Visibility NotesVisibility { get; init; }
        /// <summary>Gets the formatted cost display.</summary>
        public required string CostText { get; init; }
        /// <summary>Gets whether the attached documents chip strip is visible.</summary>
        public required Visibility AttachmentsVisibility { get; init; }
        /// <summary>Gets the list of clickable attachment chips for this record.</summary>
        public required List<RecordAttachmentChipViewModel> Attachments { get; init; }
        /// <summary>Gets whether an active reminder badge is shown.</summary>
        public required Visibility ReminderVisibility { get; init; }
        /// <summary>Gets the formatted reminder status summary.</summary>
        public required string ReminderText { get; init; }
        /// <summary>Gets the reminder badge foreground brush.</summary>
        public required SolidColorBrush ReminderBrush { get; init; }
        /// <summary>Gets the reminder badge translucent background brush.</summary>
        public required SolidColorBrush ReminderSoftBrush { get; init; }
    }

    /// <summary>
    /// Full vehicle maintenance workspace supporting vehicle switching, vehicle profile banner stats,
    /// live search/category/sort filtering, PDF export, CRUD operations on records, and interactive document attachments.
    /// </summary>
    public sealed partial class MaintenanceLogPage : Page
    {
        private GarageStore Store => App.Garage;
        private bool _suppressSelectionEvents;

        /// <summary>
        /// Initializes the page and populates static category filter and sort dropdown options.
        /// </summary>
        public MaintenanceLogPage()
        {
            InitializeComponent();

            var categories = new List<string> { "All Categories" };
            categories.AddRange(MaintenanceCategories.Names);
            CategoryFilterCombo.ItemsSource = categories;
            CategoryFilterCombo.SelectedIndex = 0;

            SortCombo.ItemsSource = new List<string>
            {
                "Newest First",
                "Oldest First",
                "Highest Odometer",
                "Highest Cost",
                "Lowest Cost"
            };
            SortCombo.SelectedIndex = 0;
        }

        /// <summary>
        /// Focuses any passed <see cref="Vehicle"/> navigation parameter, subscribes to store updates,
        /// and refreshes the vehicle selector and timeline.
        /// </summary>
        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            if (e.Parameter is Vehicle passedVehicle && Store.Vehicles.Contains(passedVehicle))
            {
                Store.SelectedVehicle = passedVehicle;
            }

            Store.DataChanged += Store_DataChanged;
            RefreshVehicleSelector();
        }

        /// <summary>Unsubscribes from store updates when navigating away from the page.</summary>
        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            base.OnNavigatedFrom(e);
            Store.DataChanged -= Store_DataChanged;
        }

        /// <summary>Marshals store updates onto the UI thread.</summary>
        private void Store_DataChanged(object? sender, EventArgs e)
        {
            DispatcherQueue.TryEnqueue(RefreshVehicleSelector);
        }

        /// <summary>
        /// Rebinds the top vehicle dropdown while preserving the active <see cref="GarageStore.SelectedVehicle"/>.
        /// </summary>
        private void RefreshVehicleSelector()
        {
            _suppressSelectionEvents = true;
            try
            {
                VehicleSelectorCombo.ItemsSource = Store.Vehicles.ToList();

                if (Store.Vehicles.Count == 0)
                {
                    Store.SelectedVehicle = null;
                    VehicleSelectorCombo.SelectedIndex = -1;
                }
                else
                {
                    Vehicle target = Store.SelectedVehicle is not null && Store.Vehicles.Contains(Store.SelectedVehicle)
                        ? Store.SelectedVehicle
                        : Store.Vehicles[0];
                    Store.SelectedVehicle = target;
                    VehicleSelectorCombo.SelectedItem = target;
                }
            }
            finally
            {
                _suppressSelectionEvents = false;
            }

            RefreshSelectedVehicleView();
        }

        /// <summary>
        /// Updates the vehicle profile banner, spec tags, summary statistics, and action button states
        /// for the currently selected vehicle.
        /// </summary>
        private void RefreshSelectedVehicleView()
        {
            Vehicle? vehicle = Store.SelectedVehicle;
            bool hasVehicle = vehicle is not null;

            NoVehiclesState.Visibility = hasVehicle ? Visibility.Collapsed : Visibility.Visible;
            VehicleBannerCard.Visibility = hasVehicle ? Visibility.Visible : Visibility.Collapsed;
            FilterToolbar.Visibility = hasVehicle ? Visibility.Visible : Visibility.Collapsed;
            RecordsContainer.Visibility = hasVehicle ? Visibility.Visible : Visibility.Collapsed;

            EditVehicleButton.IsEnabled = hasVehicle;
            ExportPdfButton.IsEnabled = hasVehicle;
            DeleteVehicleButton.IsEnabled = hasVehicle;

            if (vehicle is null)
            {
                return;
            }

            AppSettings settings = Store.Settings;

            // Update vehicle profile banner header and spec metadata strip.
            VehicleAccentStripe.Background = UiColorHelper.BrushFromHex(vehicle.AccentHex);
            VehicleTitleText.Text = vehicle.DisplayName;
            VehiclePlateBadge.Visibility = string.IsNullOrWhiteSpace(vehicle.LicensePlate) ? Visibility.Collapsed : Visibility.Visible;
            VehiclePlateText.Text = vehicle.LicensePlate;

            var specParts = new List<string>();
            if (!string.IsNullOrWhiteSpace(vehicle.Engine)) specParts.Add(vehicle.Engine);
            if (!string.IsNullOrWhiteSpace(vehicle.FuelType)) specParts.Add(vehicle.FuelType);
            if (!string.IsNullOrWhiteSpace(vehicle.Color)) specParts.Add(vehicle.Color);
            if (!string.IsNullOrWhiteSpace(vehicle.Vin)) specParts.Add($"VIN: {vehicle.Vin}");
            if (vehicle.PurchaseDate.HasValue) specParts.Add($"Purchased {vehicle.PurchaseDate.Value:MMM yyyy}");
            VehicleSpecsLine.Text = specParts.Count > 0 ? string.Join("  •  ", specParts) : "Click edit to add VIN, engine, plate, and vehicle details.";

            LinkifiedText.SetText(VehicleNotesText, vehicle.Notes);
            VehicleNotesText.Visibility = string.IsNullOrWhiteSpace(vehicle.Notes) ? Visibility.Collapsed : Visibility.Visible;

            // Populate banner quick KPI metrics.
            StatOdometerText.Text = vehicle.LatestMileage > 0 ? settings.FormatDistance(vehicle.LatestMileage) : "—";
            StatTotalSpendText.Text = vehicle.TotalMaintenanceCost.ToString("C2");
            StatRecordCountText.Text = vehicle.MaintenanceRecords.Count.ToString("N0");

            int priced = vehicle.MaintenanceRecords.Count(r => r.Cost.HasValue);
            StatAvgCostText.Text = priced > 0 ? (vehicle.TotalMaintenanceCost / priced).ToString("C2") : "—";

            RefreshFilteredRecords();
        }

        /// <summary>
        /// Filters, searches (including attached document names), sorts, and binds the selected vehicle's maintenance cards.
        /// </summary>
        private void RefreshFilteredRecords()
        {
            Vehicle? vehicle = Store.SelectedVehicle;
            if (vehicle is null)
            {
                return;
            }

            AppSettings settings = Store.Settings;
            string search = SearchBox.Text.Trim();
            string selectedCategory = CategoryFilterCombo.SelectedItem as string ?? "All Categories";

            IEnumerable<VehicleMaintenanceRecord> query = vehicle.MaintenanceRecords;

            if (!string.Equals(selectedCategory, "All Categories", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(r => string.Equals(r.Category, selectedCategory, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(r =>
                    (r.MaintenancePerformed?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (r.Notes?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (r.PartsUsed?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (r.ServiceProvider?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (r.Category?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    r.Attachments.Any(a => a.FileName.Contains(search, StringComparison.OrdinalIgnoreCase)));
            }

            query = SortCombo.SelectedIndex switch
            {
                1 => query.OrderBy(r => r.ServiceDate).ThenBy(r => r.Mileage),
                2 => query.OrderByDescending(r => r.Mileage).ThenByDescending(r => r.ServiceDate),
                3 => query.OrderByDescending(r => r.Cost ?? -1m).ThenByDescending(r => r.ServiceDate),
                4 => query.OrderBy(r => r.Cost ?? decimal.MaxValue).ThenByDescending(r => r.ServiceDate),
                _ => query.OrderByDescending(r => r.ServiceDate).ThenByDescending(r => r.Mileage)
            };

            List<VehicleMaintenanceRecord> filtered = query.ToList();
            decimal filteredSum = filtered.Sum(r => r.Cost ?? 0m);
            FilterSummaryText.Text = $"{filtered.Count} shown • {filteredSum:C2}";

            if (filtered.Count == 0)
            {
                RecordsScrollViewer.Visibility = Visibility.Collapsed;
                EmptyRecordsState.Visibility = Visibility.Visible;

                bool hasAnyRecords = vehicle.MaintenanceRecords.Count > 0;
                EmptyRecordsTitle.Text = hasAnyRecords ? "No matching records" : "No maintenance records yet";
                EmptyRecordsSubtitle.Text = hasAnyRecords
                    ? "Try clearing your search or choosing a different category filter."
                    : "Log your first oil change, inspection, or repair to start building this vehicle's history.";
                EmptyAddRecordBtn.Visibility = hasAnyRecords ? Visibility.Collapsed : Visibility.Visible;
                return;
            }

            RecordsScrollViewer.Visibility = Visibility.Visible;
            EmptyRecordsState.Visibility = Visibility.Collapsed;

            // Map active reminders by record ID so each card can render an urgency badge in O(1).
            var activeReminders = Store.GetActiveReminders(vehicle).ToDictionary(r => r.SourceRecord.Id, r => r);

            var viewModels = filtered.Select(r =>
            {
                activeReminders.TryGetValue(r.Id, out MaintenanceReminderItem? reminder);
                return new MaintenanceRecordItemViewModel
                {
                    Record = r,
                    Category = string.IsNullOrWhiteSpace(r.Category) ? "General" : r.Category,
                    CategoryBrush = UiColorHelper.BrushFromHex(r.CategoryHex),
                    CategorySoftBrush = UiColorHelper.BrushFromHex(r.CategoryHex, 28),
                    Title = r.MaintenancePerformed,
                    DateText = r.ServiceDateDisplay,
                    OdometerText = settings.FormatDistance(r.Mileage),
                    ProviderText = r.ServiceProvider,
                    ProviderVisibility = string.IsNullOrWhiteSpace(r.ServiceProvider) ? Visibility.Collapsed : Visibility.Visible,
                    PartsText = $"Parts: {r.PartsUsed}",
                    PartsVisibility = string.IsNullOrWhiteSpace(r.PartsUsed) ? Visibility.Collapsed : Visibility.Visible,
                    NotesText = r.Notes,
                    NotesVisibility = string.IsNullOrWhiteSpace(r.Notes) ? Visibility.Collapsed : Visibility.Visible,
                    CostText = r.CostDisplay,
                    AttachmentsVisibility = r.HasAttachments ? Visibility.Visible : Visibility.Collapsed,
                    Attachments = r.Attachments.Select(a => new RecordAttachmentChipViewModel
                    {
                        Record = r,
                        Attachment = a,
                        DisplayLabel = a.FileName,
                        TooltipText = $"{a.FileName} ({a.FileSizeDisplay}) — Click to open, right-click for more options",
                        Glyph = a.Glyph,
                        AccentBrush = UiColorHelper.BrushFromHex(a.AccentHex)
                    }).ToList(),
                    ReminderVisibility = reminder is not null ? Visibility.Visible : Visibility.Collapsed,
                    ReminderText = reminder is not null ? $"Next service ({reminder.StatusBadgeText}): {reminder.DueSummary}" : string.Empty,
                    ReminderBrush = UiColorHelper.BrushFromHex(reminder?.StatusHexColor ?? "#059669"),
                    ReminderSoftBrush = UiColorHelper.BrushFromHex(reminder?.StatusHexColor ?? "#059669", 28)
                };
            }).ToList();

            RecordsRepeater.ItemsSource = viewModels;
        }

        /// <summary>Switches the active vehicle when the user picks another vehicle from the header dropdown.</summary>
        private void VehicleSelectorCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressSelectionEvents)
            {
                return;
            }

            if (VehicleSelectorCombo.SelectedItem is Vehicle selected)
            {
                Store.SelectedVehicle = selected;
                RefreshSelectedVehicleView();
            }
        }

        /// <summary>Re-applies filters live as the user types in the search box.</summary>
        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => RefreshFilteredRecords();

        /// <summary>Re-applies filters and ordering when category or sort selection changes.</summary>
        private void FilterOrSort_SelectionChanged(object sender, SelectionChangedEventArgs e) => RefreshFilteredRecords();

        /// <summary>Opens the Add Vehicle dialog and adds the new vehicle to the garage.</summary>
        private async void AddVehicleButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new VehicleDialog(Store.Settings) { XamlRoot = XamlRoot };
            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            {
                await Store.AddVehicleAsync(dialog.ResultVehicle);
            }
        }

        /// <summary>Opens the Edit Vehicle dialog for the currently selected vehicle.</summary>
        private async void EditVehicleButton_Click(object sender, RoutedEventArgs e)
        {
            if (Store.SelectedVehicle is null) return;
            var dialog = new VehicleDialog(Store.Settings, Store.SelectedVehicle) { XamlRoot = XamlRoot };
            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            {
                await Store.UpdateVehicleAsync(Store.SelectedVehicle, dialog.ResultVehicle);
            }
        }

        /// <summary>Prompts for confirmation before permanently deleting the selected vehicle and its records.</summary>
        private async void DeleteVehicleButton_Click(object sender, RoutedEventArgs e)
        {
            Vehicle? vehicle = Store.SelectedVehicle;
            if (vehicle is null) return;

            var confirm = new ContentDialog
            {
                Title = "Delete Vehicle?",
                Content = $"Are you sure you want to permanently delete \"{vehicle.DisplayName}\" and all {vehicle.MaintenanceRecords.Count} of its maintenance records?",
                PrimaryButtonText = "Delete Vehicle",
                CloseButtonText = "Cancel",
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = XamlRoot
            };

            if (await confirm.ShowAsync() == ContentDialogResult.Primary)
            {
                await Store.DeleteVehicleAsync(vehicle);
            }
        }

        /// <summary>
        /// Opens a native Save File picker and exports a full PDF maintenance dossier for the selected vehicle.
        /// </summary>
        private async void ExportPdfButton_Click(object sender, RoutedEventArgs e)
        {
            Vehicle? vehicle = Store.SelectedVehicle;
            if (vehicle is null || App.MainAppWindow is null) return;

            try
            {
                var picker = new FileSavePicker
                {
                    SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                    SuggestedFileName = VehicleReportGenerator.BuildDefaultFileName(vehicle.DisplayName)
                };
                picker.FileTypeChoices.Add("PDF Document", new List<string> { ".pdf" });

                IntPtr hwnd = WindowNative.GetWindowHandle(App.MainAppWindow);
                InitializeWithWindow.Initialize(picker, hwnd);

                StorageFile? file = await picker.PickSaveFileAsync();
                if (file is null) return;

                var options = new ReportOptions { DistanceUnit = Store.Settings.DistanceUnit };
                Store.ReportGenerator.GenerateVehicleReportToFile(vehicle, file.Path, options);
                Store.Notify("PDF Report Created", $"Saved report to {file.Path}", InfoBarSeverity.Success);

                if (Store.Settings.OpenPdfAfterExport)
                {
                    Process.Start(new ProcessStartInfo(file.Path) { UseShellExecute = true });
                }
            }
            catch (Exception ex)
            {
                Store.Notify("PDF Export Failed", ex.Message, InfoBarSeverity.Error);
            }
        }

        /// <summary>Opens the Log Maintenance dialog to add a new service record to the selected vehicle.</summary>
        private async void AddRecordButton_Click(object sender, RoutedEventArgs e)
        {
            if (Store.SelectedVehicle is null) return;

            var dialog = new MaintenanceRecordDialog(
                Store.SelectedVehicle,
                Store.Settings,
                Store.GetKnownServiceProviders())
            {
                XamlRoot = XamlRoot
            };

            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            {
                await Store.AddRecordAsync(Store.SelectedVehicle, dialog.ResultRecord);
            }
        }

        /// <summary>
        /// Opens a multi-select file picker to attach one or more documents directly to an existing maintenance card.
        /// </summary>
        private async void QuickAttachDocuments_Click(object sender, RoutedEventArgs e)
        {
            if (Store.SelectedVehicle is null || App.MainAppWindow is null || sender is not Button { Tag: VehicleMaintenanceRecord record })
            {
                return;
            }

            try
            {
                var picker = new FileOpenPicker
                {
                    SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                    ViewMode = PickerViewMode.List
                };
                picker.FileTypeFilter.Add("*");

                IntPtr hwnd = WindowNative.GetWindowHandle(App.MainAppWindow);
                InitializeWithWindow.Initialize(picker, hwnd);

                IReadOnlyList<StorageFile> files = await picker.PickMultipleFilesAsync();
                if (files is null || files.Count == 0)
                {
                    return;
                }

                await Store.AddAttachmentsToRecordAsync(Store.SelectedVehicle, record, files.Select(f => f.Path));
            }
            catch (Exception ex)
            {
                Store.Notify("Attach Failed", ex.Message, InfoBarSeverity.Error);
            }
        }

        /// <summary>Opens an attached document when the user left-clicks its chip.</summary>
        private void AttachmentChip_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: RecordAttachmentChipViewModel chip })
            {
                OpenAttachment(chip.Attachment);
            }
        }

        /// <summary>Handles the "Open Document" context menu item on an attachment chip.</summary>
        private void AttachmentMenuOpen_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuFlyoutItem { Tag: RecordAttachmentChipViewModel chip })
            {
                OpenAttachment(chip.Attachment);
            }
        }

        /// <summary>Handles the "Show in File Explorer" context menu item on an attachment chip.</summary>
        private void AttachmentMenuReveal_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuFlyoutItem { Tag: RecordAttachmentChipViewModel chip })
            {
                try
                {
                    Store.AttachmentStorage.RevealInExplorer(chip.Attachment);
                }
                catch (Exception ex)
                {
                    Store.Notify("Document Unavailable", ex.Message, InfoBarSeverity.Error);
                }
            }
        }

        /// <summary>
        /// Handles the "Save Copy As..." context menu item, prompting for a destination path and copying the attachment out.
        /// </summary>
        private async void AttachmentMenuSaveCopy_Click(object sender, RoutedEventArgs e)
        {
            if (App.MainAppWindow is null || sender is not MenuFlyoutItem { Tag: RecordAttachmentChipViewModel chip })
            {
                return;
            }

            try
            {
                string ext = chip.Attachment.NormalizedExtension;
                if (string.IsNullOrWhiteSpace(ext))
                {
                    ext = ".bin";
                }

                var picker = new FileSavePicker
                {
                    SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                    SuggestedFileName = System.IO.Path.GetFileNameWithoutExtension(chip.Attachment.FileName)
                };
                picker.FileTypeChoices.Add($"{ext.TrimStart('.').ToUpperInvariant()} File", new List<string> { ext });

                IntPtr hwnd = WindowNative.GetWindowHandle(App.MainAppWindow);
                InitializeWithWindow.Initialize(picker, hwnd);

                StorageFile? destination = await picker.PickSaveFileAsync();
                if (destination is null)
                {
                    return;
                }

                await Store.AttachmentStorage.SaveCopyAsAsync(chip.Attachment, destination.Path);
                Store.Notify("Document Saved", $"Saved a copy to {destination.Path}", InfoBarSeverity.Success);
            }
            catch (Exception ex)
            {
                Store.Notify("Save Copy Failed", ex.Message, InfoBarSeverity.Error);
            }
        }

        /// <summary>Prompts for confirmation and detaches/deletes a single attached document from its record.</summary>
        private async void AttachmentMenuRemove_Click(object sender, RoutedEventArgs e)
        {
            if (Store.SelectedVehicle is null || sender is not MenuFlyoutItem { Tag: RecordAttachmentChipViewModel chip })
            {
                return;
            }

            var confirm = new ContentDialog
            {
                Title = "Remove Attached Document?",
                Content = $"Remove \"{chip.Attachment.FileName}\" from \"{chip.Record.MaintenancePerformed}\"?",
                PrimaryButtonText = "Remove",
                CloseButtonText = "Cancel",
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = XamlRoot
            };

            if (await confirm.ShowAsync() == ContentDialogResult.Primary)
            {
                await Store.RemoveAttachmentFromRecordAsync(Store.SelectedVehicle, chip.Record, chip.Attachment);
            }
        }

        /// <summary>Launches an attachment in its default Windows application and reports missing-file errors cleanly.</summary>
        private void OpenAttachment(MaintenanceAttachment attachment)
        {
            try
            {
                Store.AttachmentStorage.OpenAttachment(attachment);
            }
            catch (Exception ex)
            {
                Store.Notify("Cannot Open Document", ex.Message, InfoBarSeverity.Error);
            }
        }

        /// <summary>Opens the maintenance dialog in Edit mode for the clicked service record.</summary>
        private async void EditRecord_Click(object sender, RoutedEventArgs e)
        {
            if (Store.SelectedVehicle is null || sender is not Button { Tag: VehicleMaintenanceRecord record })
            {
                return;
            }

            var dialog = new MaintenanceRecordDialog(
                Store.SelectedVehicle,
                Store.Settings,
                Store.GetKnownServiceProviders(),
                existing: record,
                isEditMode: true)
            {
                XamlRoot = XamlRoot
            };

            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            {
                await Store.UpdateRecordAsync(Store.SelectedVehicle, record, dialog.ResultRecord);
            }
        }

        /// <summary>Opens a new maintenance dialog pre-populated from an existing record for quick repeat logging.</summary>
        private async void DuplicateRecord_Click(object sender, RoutedEventArgs e)
        {
            if (Store.SelectedVehicle is null || sender is not Button { Tag: VehicleMaintenanceRecord record })
            {
                return;
            }

            var dialog = new MaintenanceRecordDialog(
                Store.SelectedVehicle,
                Store.Settings,
                Store.GetKnownServiceProviders(),
                existing: record,
                isEditMode: false)
            {
                XamlRoot = XamlRoot
            };

            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            {
                await Store.AddRecordAsync(Store.SelectedVehicle, dialog.ResultRecord);
            }
        }

        /// <summary>Prompts for confirmation and removes the clicked maintenance record and its attached files.</summary>
        private async void DeleteRecord_Click(object sender, RoutedEventArgs e)
        {
            if (Store.SelectedVehicle is null || sender is not Button { Tag: VehicleMaintenanceRecord record })
            {
                return;
            }

            var confirm = new ContentDialog
            {
                Title = "Delete Maintenance Record?",
                Content = $"Remove \"{record.MaintenancePerformed}\" from {record.ServiceDateDisplay}?",
                PrimaryButtonText = "Delete",
                CloseButtonText = "Cancel",
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = XamlRoot
            };

            if (await confirm.ShowAsync() == ContentDialogResult.Primary)
            {
                await Store.DeleteRecordAsync(Store.SelectedVehicle, record);
            }
        }
    }
}
