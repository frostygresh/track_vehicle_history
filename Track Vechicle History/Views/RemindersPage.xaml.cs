using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Collections.Generic;
using System.Linq;
using Track_Vechicle_History.Controls;
using Track_Vechicle_History.Converters;
using Track_Vechicle_History.Models;
using Track_Vechicle_History.State;

namespace Track_Vechicle_History.Views
{
    /// <summary>
    /// Pre-formatted display model bound to each reminder card on <see cref="RemindersPage"/>.
    /// </summary>
    public sealed class ReminderRowViewModel
    {
        /// <summary>Gets the evaluated reminder item.</summary>
        public required MaintenanceReminderItem Item { get; init; }
        /// <summary>Gets the urgency badge text (<c>"Overdue"</c>, <c>"Due Soon"</c>, or <c>"Scheduled"</c>).</summary>
        public required string StatusText { get; init; }
        /// <summary>Gets the solid urgency accent brush.</summary>
        public required SolidColorBrush StatusBrush { get; init; }
        /// <summary>Gets the translucent urgency badge background brush.</summary>
        public required SolidColorBrush StatusSoftBrush { get; init; }
        /// <summary>Gets the parent vehicle name.</summary>
        public required string VehicleName { get; init; }
        /// <summary>Gets the vehicle's tag accent brush.</summary>
        public required SolidColorBrush VehicleBrush { get; init; }
        /// <summary>Gets the translucent vehicle badge background brush.</summary>
        public required SolidColorBrush VehicleSoftBrush { get; init; }
        /// <summary>Gets the maintenance category label.</summary>
        public required string Category { get; init; }
        /// <summary>Gets the recurring service title.</summary>
        public required string ServiceTitle { get; init; }
        /// <summary>Gets the due date and/or odometer countdown summary.</summary>
        public required string DueSummary { get; init; }
        /// <summary>Gets a caption noting when the service was last completed and the vehicle's current odometer.</summary>
        public required string LastDoneSummary { get; init; }
    }

    /// <summary>
    /// Dedicated reminders page displaying Overdue, Due Soon, and Scheduled maintenance intervals across
    /// one or all vehicles, with one-click completion logging and dismissal.
    /// </summary>
    public sealed partial class RemindersPage : Page
    {
        private GarageStore Store => App.Garage;
        private bool _suppressFilters;

        // Parallel backing list aligned with VehicleFilterCombo indices (index 0 = null for "All Vehicles").
        private List<Vehicle?> _vehicleFilterOptions = new();

        /// <summary>Initializes the page and configures urgency filter options.</summary>
        public RemindersPage()
        {
            InitializeComponent();
            UrgencyFilterCombo.ItemsSource = new List<string>
            {
                "All Active",
                "Overdue Only",
                "Overdue & Due Soon",
                "Scheduled Later"
            };
            UrgencyFilterCombo.SelectedIndex = 0;
        }

        /// <summary>Subscribes to garage data changes and populates filters and reminders on navigation.</summary>
        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            Store.DataChanged += Store_DataChanged;
            RefreshFiltersAndList();
        }

        /// <summary>Unsubscribes from garage events when navigating away.</summary>
        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            base.OnNavigatedFrom(e);
            Store.DataChanged -= Store_DataChanged;
        }

        /// <summary>Marshals store change notifications onto the UI thread.</summary>
        private void Store_DataChanged(object? sender, EventArgs e)
        {
            DispatcherQueue.TryEnqueue(RefreshFiltersAndList);
        }

        /// <summary>
        /// Rebuilds the vehicle filter dropdown while preserving any previously chosen vehicle filter, then refreshes rows.
        /// </summary>
        private void RefreshFiltersAndList()
        {
            _suppressFilters = true;
            try
            {
                Guid? previousVehicleId = VehicleFilterCombo.SelectedIndex > 0 && VehicleFilterCombo.SelectedIndex < _vehicleFilterOptions.Count
                    ? _vehicleFilterOptions[VehicleFilterCombo.SelectedIndex]?.Id
                    : null;

                _vehicleFilterOptions = new List<Vehicle?> { null };
                _vehicleFilterOptions.AddRange(Store.Vehicles);

                var labels = new List<string> { "All Vehicles" };
                labels.AddRange(Store.Vehicles.Select(v => v.DisplayName));

                VehicleFilterCombo.ItemsSource = labels;

                int selectedIdx = 0;
                if (previousVehicleId.HasValue)
                {
                    int found = _vehicleFilterOptions.FindIndex(v => v?.Id == previousVehicleId.Value);
                    if (found > 0) selectedIdx = found;
                }

                VehicleFilterCombo.SelectedIndex = selectedIdx;
            }
            finally
            {
                _suppressFilters = false;
            }

            RefreshList();
        }

        /// <summary>
        /// Evaluates active reminders for the selected vehicle scope, updates KPI counters, and binds filtered cards.
        /// </summary>
        private void RefreshList()
        {
            Vehicle? filterVehicle = VehicleFilterCombo.SelectedIndex > 0 && VehicleFilterCombo.SelectedIndex < _vehicleFilterOptions.Count
                ? _vehicleFilterOptions[VehicleFilterCombo.SelectedIndex]
                : null;

            List<MaintenanceReminderItem> allInScope = Store.GetActiveReminders(filterVehicle);

            OverdueCountText.Text = allInScope.Count(r => r.Urgency == ReminderUrgency.Overdue).ToString("N0");
            DueSoonCountText.Text = allInScope.Count(r => r.Urgency == ReminderUrgency.DueSoon).ToString("N0");
            ScheduledCountText.Text = allInScope.Count(r => r.Urgency == ReminderUrgency.Scheduled).ToString("N0");
            DueSoonThresholdText.Text = Store.Settings.DistanceUnit == DistanceUnit.Miles
                ? "Within 30 days or 1,000 mi"
                : "Within 30 days or 1,600 km";

            IEnumerable<MaintenanceReminderItem> filtered = UrgencyFilterCombo.SelectedIndex switch
            {
                1 => allInScope.Where(r => r.Urgency == ReminderUrgency.Overdue),
                2 => allInScope.Where(r => r.Urgency != ReminderUrgency.Scheduled),
                3 => allInScope.Where(r => r.Urgency == ReminderUrgency.Scheduled),
                _ => allInScope
            };

            AppSettings settings = Store.Settings;
            var rows = filtered.Select(item => new ReminderRowViewModel
            {
                Item = item,
                StatusText = item.StatusBadgeText,
                StatusBrush = UiColorHelper.BrushFromHex(item.StatusHexColor),
                StatusSoftBrush = UiColorHelper.BrushFromHex(item.StatusHexColor, 28),
                VehicleName = item.Vehicle.Name,
                VehicleBrush = UiColorHelper.BrushFromHex(item.Vehicle.AccentHex),
                VehicleSoftBrush = UiColorHelper.BrushFromHex(item.Vehicle.AccentHex, 26),
                Category = item.SourceRecord.Category,
                ServiceTitle = item.SourceRecord.MaintenancePerformed,
                DueSummary = item.DueSummary,
                LastDoneSummary = $"Last performed {item.SourceRecord.ServiceDateDisplay} at {settings.FormatDistance(item.SourceRecord.Mileage)}  •  Current odometer: {settings.FormatDistance(item.Vehicle.LatestMileage)}"
            }).ToList();

            EmptyStateCard.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            RemindersScrollViewer.Visibility = rows.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            RemindersRepeater.ItemsSource = rows;
        }

        /// <summary>Re-filters reminders when the vehicle or status dropdown changes.</summary>
        private void FilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_suppressFilters)
            {
                RefreshList();
            }
        }

        /// <summary>
        /// Opens a pre-filled maintenance dialog for the completed service and dismisses the old reminder upon saving.
        /// </summary>
        private async void CompleteReminder_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: MaintenanceReminderItem item })
            {
                return;
            }

            var dialog = new MaintenanceRecordDialog(
                item.Vehicle,
                Store.Settings,
                Store.GetKnownServiceProviders(),
                existing: item.SourceRecord,
                isEditMode: false)
            {
                XamlRoot = XamlRoot
            };

            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            {
                await Store.DismissReminderAsync(item.Vehicle, item.SourceRecord);
                await Store.AddRecordAsync(item.Vehicle, dialog.ResultRecord);
            }
        }

        /// <summary>Dismisses the selected reminder without deleting its historical maintenance record.</summary>
        private async void DismissReminder_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: MaintenanceReminderItem item })
            {
                await Store.DismissReminderAsync(item.Vehicle, item.SourceRecord);
            }
        }
    }
}
