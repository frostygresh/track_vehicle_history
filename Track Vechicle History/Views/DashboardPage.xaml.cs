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
    /// Pre-formatted display model bound to each vehicle card in <see cref="DashboardPage"/>.
    /// </summary>
    public sealed class VehicleCardViewModel
    {
        /// <summary>Gets the backing vehicle entity for card actions.</summary>
        public required Vehicle Vehicle { get; init; }
        /// <summary>Gets the vehicle's display nickname.</summary>
        public required string Name { get; init; }
        /// <summary>Gets the secondary vehicle descriptor (Year Make Model or Fuel Type).</summary>
        public required string Subtitle { get; init; }
        /// <summary>Gets the license plate text.</summary>
        public required string LicensePlate { get; init; }
        /// <summary>Gets whether the license plate badge should be shown.</summary>
        public required Visibility PlateVisibility { get; init; }
        /// <summary>Gets the top accent stripe brush.</summary>
        public required SolidColorBrush AccentBrush { get; init; }
        /// <summary>Gets the formatted latest odometer reading.</summary>
        public required string OdometerText { get; init; }
        /// <summary>Gets the formatted cumulative maintenance cost.</summary>
        public required string TotalSpendText { get; init; }
        /// <summary>Gets the formatted maintenance record count.</summary>
        public required string RecordCountText { get; init; }
        /// <summary>Gets a caption summarizing the most recent service performed.</summary>
        public required string LastServiceCaption { get; init; }
        /// <summary>Gets whether an urgent maintenance alert banner is shown on the card.</summary>
        public required Visibility AlertVisibility { get; init; }
        /// <summary>Gets the urgent reminder alert message.</summary>
        public required string AlertText { get; init; }
        /// <summary>Gets the soft translucent background brush for the alert pill.</summary>
        public required SolidColorBrush AlertBackgroundBrush { get; init; }
        /// <summary>Gets the foreground brush for the alert pill text.</summary>
        public required SolidColorBrush AlertForegroundBrush { get; init; }
    }

    /// <summary>
    /// Display row model for an item in the Dashboard's upcoming reminders panel.
    /// </summary>
    public sealed class DashboardReminderViewModel
    {
        /// <summary>Gets the evaluated reminder item.</summary>
        public required MaintenanceReminderItem Reminder { get; init; }
        /// <summary>Gets the parent vehicle name.</summary>
        public required string VehicleName { get; init; }
        /// <summary>Gets the maintenance task title.</summary>
        public required string Title { get; init; }
        /// <summary>Gets the due date and/or distance summary.</summary>
        public required string DueSummary { get; init; }
        /// <summary>Gets the urgency badge caption.</summary>
        public required string BadgeText { get; init; }
        /// <summary>Gets the soft translucent background brush for the urgency badge.</summary>
        public required SolidColorBrush BadgeBackground { get; init; }
        /// <summary>Gets the foreground text brush for the urgency badge.</summary>
        public required SolidColorBrush BadgeForeground { get; init; }
    }

    /// <summary>
    /// Display row model for an item in the Dashboard's recent service activity feed.
    /// </summary>
    public sealed class RecentActivityViewModel
    {
        /// <summary>Gets the maintenance performed description.</summary>
        public required string Title { get; init; }
        /// <summary>Gets a combined vehicle, odometer, and category subtitle.</summary>
        public required string Subtitle { get; init; }
        /// <summary>Gets the formatted cost string.</summary>
        public required string CostText { get; init; }
        /// <summary>Gets the formatted service date.</summary>
        public required string DateText { get; init; }
        /// <summary>Gets the category color bar brush.</summary>
        public required SolidColorBrush CategoryBrush { get; init; }
    }

    /// <summary>
    /// Landing overview page showing fleet KPIs, interactive vehicle cards, urgent service reminders,
    /// recent maintenance activity, and an empty-state onboarding hero when no vehicles exist.
    /// </summary>
    public sealed partial class DashboardPage : Page
    {
        private GarageStore Store => App.Garage;

        /// <summary>Initializes the Dashboard page.</summary>
        public DashboardPage()
        {
            InitializeComponent();
        }

        /// <summary>Subscribes to garage data updates and populates dashboard widgets on navigation.</summary>
        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            Store.DataChanged += Store_DataChanged;
            RefreshView();
        }

        /// <summary>Unsubscribes from store events to prevent memory leaks when leaving the page.</summary>
        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            base.OnNavigatedFrom(e);
            Store.DataChanged -= Store_DataChanged;
        }

        /// <summary>Marshals store change notifications onto the UI thread to re-render KPIs and cards.</summary>
        private void Store_DataChanged(object? sender, EventArgs e)
        {
            DispatcherQueue.TryEnqueue(RefreshView);
        }

        /// <summary>
        /// Recomputes fleet KPI totals, vehicle cards, top five reminders, and the six most recent service entries.
        /// </summary>
        private void RefreshView()
        {
            bool hasVehicles = Store.Vehicles.Count > 0;
            EmptyStateCard.Visibility = hasVehicles ? Visibility.Collapsed : Visibility.Visible;
            DashboardContentPanel.Visibility = hasVehicles ? Visibility.Visible : Visibility.Collapsed;
            QuickLogButton.IsEnabled = hasVehicles;

            if (!hasVehicles)
            {
                HeaderSubtitleText.Text = "Get started by adding your first vehicle or loading sample data.";
                return;
            }

            AppSettings settings = Store.Settings;
            var allRecords = Store.Vehicles.SelectMany(v => v.MaintenanceRecords.Select(r => (Vehicle: v, Record: r))).ToList();
            var reminders = Store.GetActiveReminders();
            int overdueCount = reminders.Count(r => r.Urgency == ReminderUrgency.Overdue);
            int soonCount = reminders.Count(r => r.Urgency == ReminderUrgency.DueSoon);

            HeaderSubtitleText.Text = $"Tracking {Store.Vehicles.Count} {(Store.Vehicles.Count == 1 ? "vehicle" : "vehicles")} with {allRecords.Count:N0} maintenance {(allRecords.Count == 1 ? "record" : "records")}.";

            // Populate top-level KPI summary cards.
            KpiVehiclesValue.Text = Store.Vehicles.Count.ToString("N0");
            KpiVehiclesSub.Text = $"{allRecords.Count:N0} total service {(allRecords.Count == 1 ? "record" : "records")}";

            decimal totalSpend = allRecords.Sum(x => x.Record.Cost ?? 0m);
            decimal ytdSpend = allRecords.Where(x => x.Record.ServiceDate.Year == DateTime.Now.Year).Sum(x => x.Record.Cost ?? 0m);
            KpiSpendValue.Text = totalSpend.ToString("C2");
            KpiSpendSub.Text = $"{ytdSpend:C2} spent in {DateTime.Now.Year}";

            int alertCount = overdueCount + soonCount;
            KpiAlertsValue.Text = alertCount.ToString("N0");
            if (overdueCount > 0)
            {
                KpiAlertsSub.Text = $"{overdueCount} overdue, {soonCount} due soon";
                KpiAlertsIcon.Foreground = UiColorHelper.BrushFromHex("#DC2626");
            }
            else if (soonCount > 0)
            {
                KpiAlertsSub.Text = $"{soonCount} due within 30 days";
                KpiAlertsIcon.Foreground = UiColorHelper.BrushFromHex("#D97706");
            }
            else
            {
                KpiAlertsSub.Text = reminders.Count > 0 ? $"{reminders.Count} scheduled ahead" : "All vehicles up to date";
                KpiAlertsIcon.Foreground = UiColorHelper.BrushFromHex("#059669");
            }

            var latest = allRecords.OrderByDescending(x => x.Record.ServiceDate).FirstOrDefault();
            if (latest.Record is not null)
            {
                KpiLastServiceValue.Text = latest.Record.ServiceDate.ToString("MMM d, yyyy");
                KpiLastServiceSub.Text = $"{latest.Vehicle.Name} • {latest.Record.MaintenancePerformed}";
            }
            else
            {
                KpiLastServiceValue.Text = "—";
                KpiLastServiceSub.Text = "No services logged yet";
            }

            // Build per-vehicle summary cards with highest-priority alert banners.
            var cardModels = new List<VehicleCardViewModel>();
            foreach (Vehicle v in Store.Vehicles)
            {
                var vReminders = reminders.Where(r => r.Vehicle.Id == v.Id).ToList();
                var topAlert = vReminders.FirstOrDefault(r => r.Urgency != ReminderUrgency.Scheduled);
                var lastRec = v.MaintenanceRecords.OrderByDescending(r => r.ServiceDate).FirstOrDefault();

                string subtitle = !string.IsNullOrWhiteSpace(v.YearMakeModel)
                    ? v.YearMakeModel
                    : (!string.IsNullOrWhiteSpace(v.FuelType) ? v.FuelType : "Vehicle");

                cardModels.Add(new VehicleCardViewModel
                {
                    Vehicle = v,
                    Name = v.Name,
                    Subtitle = subtitle,
                    LicensePlate = v.LicensePlate,
                    PlateVisibility = string.IsNullOrWhiteSpace(v.LicensePlate) ? Visibility.Collapsed : Visibility.Visible,
                    AccentBrush = UiColorHelper.BrushFromHex(v.AccentHex),
                    OdometerText = v.LatestMileage > 0 ? settings.FormatDistance(v.LatestMileage) : "—",
                    TotalSpendText = v.TotalMaintenanceCost.ToString("C2"),
                    RecordCountText = v.MaintenanceRecords.Count.ToString("N0"),
                    LastServiceCaption = lastRec is not null
                        ? $"Last service: {lastRec.ServiceDate:MMM d, yyyy} — {lastRec.MaintenancePerformed}"
                        : "No maintenance logged yet",
                    AlertVisibility = topAlert is not null ? Visibility.Visible : Visibility.Collapsed,
                    AlertText = topAlert is not null
                        ? $"{topAlert.StatusBadgeText}: {topAlert.SourceRecord.MaintenancePerformed}"
                        : string.Empty,
                    AlertBackgroundBrush = UiColorHelper.BrushFromHex(topAlert?.StatusHexColor ?? "#059669", 30),
                    AlertForegroundBrush = UiColorHelper.BrushFromHex(topAlert?.StatusHexColor ?? "#059669")
                });
            }
            VehicleCardsRepeater.ItemsSource = cardModels;

            // Populate the top five upcoming/overdue reminders panel.
            var topReminders = reminders.Take(5).Select(r => new DashboardReminderViewModel
            {
                Reminder = r,
                VehicleName = r.Vehicle.Name,
                Title = r.SourceRecord.MaintenancePerformed,
                DueSummary = r.DueSummary,
                BadgeText = r.StatusBadgeText,
                BadgeBackground = UiColorHelper.BrushFromHex(r.StatusHexColor, 32),
                BadgeForeground = UiColorHelper.BrushFromHex(r.StatusHexColor)
            }).ToList();

            NoRemindersText.Visibility = topReminders.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            UpcomingRemindersRepeater.ItemsSource = topReminders;

            // Populate the six most recent maintenance events across the entire fleet.
            var recent = allRecords
                .OrderByDescending(x => x.Record.ServiceDate)
                .ThenByDescending(x => x.Record.Mileage)
                .Take(6)
                .Select(x => new RecentActivityViewModel
                {
                    Title = x.Record.MaintenancePerformed,
                    Subtitle = $"{x.Vehicle.Name} • {settings.FormatDistance(x.Record.Mileage)} • {x.Record.Category}",
                    CostText = x.Record.CostDisplay,
                    DateText = x.Record.ServiceDate.ToString("MMM d, yyyy"),
                    CategoryBrush = UiColorHelper.BrushFromHex(x.Record.CategoryHex)
                }).ToList();

            NoActivityText.Visibility = recent.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            RecentActivityRepeater.ItemsSource = recent;
        }

        /// <summary>Opens the Add Vehicle dialog and persists the newly created vehicle.</summary>
        private async void AddVehicleButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new VehicleDialog(Store.Settings) { XamlRoot = XamlRoot };
            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            {
                await Store.AddVehicleAsync(dialog.ResultVehicle);
            }
        }

        /// <summary>Opens the Log Maintenance dialog for the currently selected (or first) vehicle.</summary>
        private async void QuickLogButton_Click(object sender, RoutedEventArgs e)
        {
            Vehicle? target = Store.SelectedVehicle ?? Store.Vehicles.FirstOrDefault();
            if (target is null)
            {
                return;
            }

            var dialog = new MaintenanceRecordDialog(target, Store.Settings, Store.GetKnownServiceProviders())
            {
                XamlRoot = XamlRoot
            };

            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            {
                await Store.AddRecordAsync(target, dialog.ResultRecord);
            }
        }

        /// <summary>Populates the garage with built-in sample vehicles and maintenance history.</summary>
        private async void LoadSampleDataButton_Click(object sender, RoutedEventArgs e)
        {
            await Store.LoadSampleDataAsync();
        }

        /// <summary>Navigates directly to the Maintenance Log page focused on the clicked vehicle.</summary>
        private void OpenVehicleHistory_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: Vehicle vehicle })
            {
                App.MainAppWindow?.NavigateToSection("maintenance", vehicle);
            }
        }

        /// <summary>Opens the Log Maintenance dialog specifically for the vehicle card clicked.</summary>
        private async void LogForVehicle_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: Vehicle vehicle })
            {
                var dialog = new MaintenanceRecordDialog(vehicle, Store.Settings, Store.GetKnownServiceProviders())
                {
                    XamlRoot = XamlRoot
                };

                if (await dialog.ShowAsync() == ContentDialogResult.Primary)
                {
                    await Store.AddRecordAsync(vehicle, dialog.ResultRecord);
                }
            }
        }

        /// <summary>Opens the Edit Vehicle dialog for the clicked vehicle card.</summary>
        private async void EditVehicle_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: Vehicle vehicle })
            {
                var dialog = new VehicleDialog(Store.Settings, vehicle) { XamlRoot = XamlRoot };
                if (await dialog.ShowAsync() == ContentDialogResult.Primary)
                {
                    await Store.UpdateVehicleAsync(vehicle, dialog.ResultVehicle);
                }
            }
        }

        /// <summary>
        /// Opens a pre-filled maintenance dialog to log completion of a reminder, automatically dismissing
        /// the previous reminder once the new service record is saved.
        /// </summary>
        private async void CompleteReminder_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: MaintenanceReminderItem reminder })
            {
                var dialog = new MaintenanceRecordDialog(
                    reminder.Vehicle,
                    Store.Settings,
                    Store.GetKnownServiceProviders(),
                    existing: reminder.SourceRecord,
                    isEditMode: false)
                {
                    XamlRoot = XamlRoot
                };

                if (await dialog.ShowAsync() == ContentDialogResult.Primary)
                {
                    await Store.DismissReminderAsync(reminder.Vehicle, reminder.SourceRecord);
                    await Store.AddRecordAsync(reminder.Vehicle, dialog.ResultRecord);
                }
            }
        }

        /// <summary>Navigates to the full Upcoming &amp; Reminders page.</summary>
        private void ViewAllReminders_Click(object sender, RoutedEventArgs e)
        {
            App.MainAppWindow?.NavigateToSection("reminders");
        }
    }
}
