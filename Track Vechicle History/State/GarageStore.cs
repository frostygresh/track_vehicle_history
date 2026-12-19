using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Track_Vechicle_History.Models;
using Track_Vechicle_History.Services;

namespace Track_Vechicle_History.State
{
    /// <summary>
    /// Payload raised by <see cref="GarageStore.StatusNotification"/> to display floating <see cref="InfoBar"/> feedback.
    /// </summary>
    /// <param name="Title">Short notification heading.</param>
    /// <param name="Message">Detailed status or error description.</param>
    /// <param name="Severity">Visual severity styling for the toast banner.</param>
    public sealed record StatusMessageEventArgs(string Title, string Message, InfoBarSeverity Severity);

    /// <summary>
    /// Central application state store coordinating vehicles, maintenance records, attachments,
    /// reminders, user settings, persistence with rollback safety, and cross-page change notifications.
    /// </summary>
    public sealed class GarageStore
    {
        private readonly VehicleHistoryStore _historyStore = new();
        private readonly SettingsService _settingsService = new();
        private readonly VehicleReportGenerator _reportGenerator = new();
        private readonly CsvExportService _csvExportService = new();
        private readonly AttachmentStorageService _attachmentStorage = new();

        /// <summary>Gets the alphabetically sorted observable collection of vehicles in the user's garage.</summary>
        public ObservableCollection<Vehicle> Vehicles { get; } = new();

        /// <summary>Gets or sets the currently focused vehicle shared across views.</summary>
        public Vehicle? SelectedVehicle { get; set; }

        /// <summary>Gets the active user preferences loaded from disk.</summary>
        public AppSettings Settings { get; private set; } = new();

        /// <summary>Gets the shared PDF report generator service.</summary>
        public VehicleReportGenerator ReportGenerator => _reportGenerator;

        /// <summary>Gets the shared CSV spreadsheet exporter service.</summary>
        public CsvExportService CsvExportService => _csvExportService;

        /// <summary>Gets the shared local attachment file storage service.</summary>
        public AttachmentStorageService AttachmentStorage => _attachmentStorage;

        /// <summary>Gets the full filesystem path of the active vehicle history JSON file.</summary>
        public string DataFilePath => _historyStore.FilePath;

        /// <summary>Raised whenever vehicles, maintenance records, attachments, or unit settings change.</summary>
        public event EventHandler? DataChanged;

        /// <summary>Raised whenever <see cref="Settings"/> are loaded or updated.</summary>
        public event EventHandler? SettingsChanged;

        /// <summary>Raised to surface user-facing success, warning, informational, or error notifications.</summary>
        public event EventHandler<StatusMessageEventArgs>? StatusNotification;

        /// <summary>
        /// Loads user settings and persisted vehicle history from disk at application startup.
        /// </summary>
        public async Task InitializeAsync()
        {
            Settings = await _settingsService.LoadAsync();
            SettingsChanged?.Invoke(this, EventArgs.Empty);

            try
            {
                List<Vehicle> loaded = await _historyStore.LoadAsync();
                Vehicles.Clear();
                foreach (Vehicle v in loaded.OrderBy(v => v.DisplayName))
                {
                    Vehicles.Add(v);
                }

                SelectedVehicle = Vehicles.FirstOrDefault();
                DataChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                Notify("Load Failed", $"Could not read saved vehicle history: {ex.Message}", InfoBarSeverity.Error);
            }
        }

        /// <summary>
        /// Emits a status notification to be rendered by the main window's global <see cref="InfoBar"/>.
        /// </summary>
        /// <param name="title">Short notification title.</param>
        /// <param name="message">Notification body message.</param>
        /// <param name="severity">Severity indicator controlling icon and auto-dismiss behavior.</param>
        public void Notify(string title, string message, InfoBarSeverity severity = InfoBarSeverity.Informational)
        {
            StatusNotification?.Invoke(this, new StatusMessageEventArgs(title, message, severity));
        }

        /// <summary>
        /// Adds a new vehicle to the garage and persists the change, rolling back in memory if saving fails.
        /// </summary>
        /// <param name="vehicle">The new vehicle to add.</param>
        /// <returns><c>true</c> if persisted successfully; otherwise <c>false</c>.</returns>
        public async Task<bool> AddVehicleAsync(Vehicle vehicle)
        {
            Vehicles.Add(vehicle);
            SortVehiclesInPlace();
            SelectedVehicle = vehicle;

            try
            {
                await _historyStore.SaveAsync(Vehicles.ToList());
                DataChanged?.Invoke(this, EventArgs.Empty);
                Notify("Vehicle Added", $"Added {vehicle.DisplayName} to your garage.", InfoBarSeverity.Success);
                return true;
            }
            catch (Exception ex)
            {
                // Revert in-memory state if disk persistence fails.
                Vehicles.Remove(vehicle);
                SelectedVehicle = Vehicles.FirstOrDefault();
                Notify("Save Failed", $"Unable to add vehicle: {ex.Message}", InfoBarSeverity.Error);
                return false;
            }
        }

        /// <summary>
        /// Updates profile metadata on an existing vehicle with automatic snapshot rollback on persistence failure.
        /// </summary>
        /// <param name="target">The existing vehicle instance in <see cref="Vehicles"/>.</param>
        /// <param name="updatedValues">A vehicle object holding the edited profile fields.</param>
        /// <returns><c>true</c> if saved successfully; otherwise <c>false</c>.</returns>
        public async Task<bool> UpdateVehicleAsync(Vehicle target, Vehicle updatedValues)
        {
            Vehicle snapshot = target.CloneMetadata();
            ApplyVehicleMetadata(target, updatedValues);
            SortVehiclesInPlace();

            try
            {
                await _historyStore.SaveAsync(Vehicles.ToList());
                DataChanged?.Invoke(this, EventArgs.Empty);
                Notify("Vehicle Updated", $"Saved changes for {target.DisplayName}.", InfoBarSeverity.Success);
                return true;
            }
            catch (Exception ex)
            {
                ApplyVehicleMetadata(target, snapshot);
                SortVehiclesInPlace();
                Notify("Save Failed", $"Unable to update vehicle: {ex.Message}", InfoBarSeverity.Error);
                return false;
            }
        }

        /// <summary>
        /// Permanently deletes a vehicle, its maintenance records, and any stored attachment files on disk.
        /// </summary>
        /// <param name="vehicle">The vehicle to delete.</param>
        /// <returns><c>true</c> if deleted successfully; otherwise <c>false</c>.</returns>
        public async Task<bool> DeleteVehicleAsync(Vehicle vehicle)
        {
            int index = Vehicles.IndexOf(vehicle);
            if (index < 0)
            {
                return false;
            }

            Vehicles.RemoveAt(index);
            if (SelectedVehicle == vehicle)
            {
                SelectedVehicle = Vehicles.Count > 0 ? Vehicles[Math.Clamp(index, 0, Vehicles.Count - 1)] : null;
            }

            try
            {
                await _historyStore.SaveAsync(Vehicles.ToList());

                // Delete attachment files only after JSON save succeeds so rollback stays intact if I/O fails.
                _attachmentStorage.DeleteAttachmentFiles(vehicle.MaintenanceRecords.SelectMany(r => r.Attachments));
                DataChanged?.Invoke(this, EventArgs.Empty);
                Notify("Vehicle Removed", $"Deleted {vehicle.DisplayName} and its maintenance records.", InfoBarSeverity.Informational);
                return true;
            }
            catch (Exception ex)
            {
                Vehicles.Insert(Math.Clamp(index, 0, Vehicles.Count), vehicle);
                SelectedVehicle = vehicle;
                Notify("Delete Failed", $"Unable to delete vehicle: {ex.Message}", InfoBarSeverity.Error);
                return false;
            }
        }

        /// <summary>
        /// Appends a new maintenance record to <paramref name="vehicle"/>, advancing the vehicle's
        /// <see cref="Vehicle.CurrentMileage"/> if the record's odometer reading is higher.
        /// </summary>
        /// <param name="vehicle">The parent vehicle.</param>
        /// <param name="record">The maintenance record to save.</param>
        /// <returns><c>true</c> if saved successfully; otherwise <c>false</c>.</returns>
        public async Task<bool> AddRecordAsync(Vehicle vehicle, VehicleMaintenanceRecord record)
        {
            if (string.IsNullOrWhiteSpace(record.Category))
            {
                record.Category = "General";
            }

            int? previousMileage = vehicle.CurrentMileage;
            vehicle.MaintenanceRecords.Add(record);

            // Keep the vehicle's headline odometer automatically in sync with newer higher-mileage services.
            if (!vehicle.CurrentMileage.HasValue || record.Mileage > vehicle.CurrentMileage.Value)
            {
                vehicle.CurrentMileage = record.Mileage;
            }

            try
            {
                await _historyStore.SaveAsync(Vehicles.ToList());
                DataChanged?.Invoke(this, EventArgs.Empty);
                Notify("Service Logged", $"Saved \"{record.MaintenancePerformed}\" for {vehicle.Name}.", InfoBarSeverity.Success);
                return true;
            }
            catch (Exception ex)
            {
                vehicle.MaintenanceRecords.Remove(record);
                vehicle.CurrentMileage = previousMileage;
                Notify("Save Failed", $"Unable to save maintenance record: {ex.Message}", InfoBarSeverity.Error);
                return false;
            }
        }

        /// <summary>
        /// Applies edited values to an existing maintenance record and deletes any attachment files that were removed.
        /// </summary>
        /// <param name="vehicle">The parent vehicle.</param>
        /// <param name="target">The existing maintenance record to mutate.</param>
        /// <param name="updated">The edited record values produced by the dialog.</param>
        /// <returns><c>true</c> if saved successfully; otherwise <c>false</c>.</returns>
        public async Task<bool> UpdateRecordAsync(Vehicle vehicle, VehicleMaintenanceRecord target, VehicleMaintenanceRecord updated)
        {
            VehicleMaintenanceRecord snapshot = target.Clone();
            int? previousMileage = vehicle.CurrentMileage;

            ApplyRecordValues(target, updated);
            if (!vehicle.CurrentMileage.HasValue || target.Mileage > vehicle.CurrentMileage.Value)
            {
                vehicle.CurrentMileage = target.Mileage;
            }

            try
            {
                await _historyStore.SaveAsync(Vehicles.ToList());

                // Clean up stored files for any attachments that were removed during this edit.
                var remainingIds = target.Attachments.Select(a => a.Id).ToHashSet();
                var removedAttachments = snapshot.Attachments.Where(a => !remainingIds.Contains(a.Id)).ToList();
                _attachmentStorage.DeleteAttachmentFiles(removedAttachments);

                DataChanged?.Invoke(this, EventArgs.Empty);
                Notify("Record Updated", $"Updated \"{target.MaintenancePerformed}\".", InfoBarSeverity.Success);
                return true;
            }
            catch (Exception ex)
            {
                ApplyRecordValues(target, snapshot);
                vehicle.CurrentMileage = previousMileage;
                Notify("Save Failed", $"Unable to update record: {ex.Message}", InfoBarSeverity.Error);
                return false;
            }
        }

        /// <summary>
        /// Deletes a maintenance record from <paramref name="vehicle"/> and removes its stored attachment files.
        /// </summary>
        /// <param name="vehicle">The parent vehicle.</param>
        /// <param name="record">The maintenance record to delete.</param>
        /// <returns><c>true</c> if deleted successfully; otherwise <c>false</c>.</returns>
        public async Task<bool> DeleteRecordAsync(Vehicle vehicle, VehicleMaintenanceRecord record)
        {
            int index = vehicle.MaintenanceRecords.IndexOf(record);
            if (index < 0)
            {
                return false;
            }

            vehicle.MaintenanceRecords.RemoveAt(index);

            try
            {
                await _historyStore.SaveAsync(Vehicles.ToList());
                _attachmentStorage.DeleteAttachmentFiles(record.Attachments);
                DataChanged?.Invoke(this, EventArgs.Empty);
                Notify("Record Deleted", $"Removed \"{record.MaintenancePerformed}\".", InfoBarSeverity.Informational);
                return true;
            }
            catch (Exception ex)
            {
                vehicle.MaintenanceRecords.Insert(Math.Clamp(index, 0, vehicle.MaintenanceRecords.Count), record);
                Notify("Delete Failed", $"Unable to delete record: {ex.Message}", InfoBarSeverity.Error);
                return false;
            }
        }

        /// <summary>
        /// Imports one or more external files and attaches them directly to an existing maintenance record.
        /// Cleans up imported copies automatically if persisting the JSON fails.
        /// </summary>
        /// <param name="vehicle">The parent vehicle.</param>
        /// <param name="record">The target maintenance record.</param>
        /// <param name="sourceFilePaths">Paths of files to copy into managed storage.</param>
        /// <returns>The number of documents successfully attached.</returns>
        public async Task<int> AddAttachmentsToRecordAsync(Vehicle vehicle, VehicleMaintenanceRecord record, IEnumerable<string> sourceFilePaths)
        {
            var imported = new List<MaintenanceAttachment>();
            try
            {
                foreach (string path in sourceFilePaths)
                {
                    MaintenanceAttachment attachment = await _attachmentStorage.ImportFileAsync(path);
                    imported.Add(attachment);
                }

                if (imported.Count == 0)
                {
                    return 0;
                }

                record.Attachments.AddRange(imported);
                await _historyStore.SaveAsync(Vehicles.ToList());
                DataChanged?.Invoke(this, EventArgs.Empty);
                Notify(
                    "Documents Attached",
                    $"Attached {imported.Count} {(imported.Count == 1 ? "document" : "documents")} to \"{record.MaintenancePerformed}\".",
                    InfoBarSeverity.Success);
                return imported.Count;
            }
            catch (Exception ex)
            {
                // Roll back both metadata and copied files so partial imports never leave orphans.
                foreach (MaintenanceAttachment item in imported)
                {
                    record.Attachments.Remove(item);
                }

                _attachmentStorage.DeleteAttachmentFiles(imported);
                Notify("Attach Failed", $"Could not attach document: {ex.Message}", InfoBarSeverity.Error);
                return 0;
            }
        }

        /// <summary>
        /// Detaches a single document from <paramref name="record"/> and deletes its stored file on disk.
        /// </summary>
        /// <param name="vehicle">The parent vehicle.</param>
        /// <param name="record">The maintenance record owning the attachment.</param>
        /// <param name="attachment">The attachment to remove.</param>
        /// <returns><c>true</c> if removed successfully; otherwise <c>false</c>.</returns>
        public async Task<bool> RemoveAttachmentFromRecordAsync(Vehicle vehicle, VehicleMaintenanceRecord record, MaintenanceAttachment attachment)
        {
            int index = record.Attachments.IndexOf(attachment);
            if (index < 0)
            {
                return false;
            }

            record.Attachments.RemoveAt(index);

            try
            {
                await _historyStore.SaveAsync(Vehicles.ToList());
                _attachmentStorage.DeleteAttachmentFile(attachment);
                DataChanged?.Invoke(this, EventArgs.Empty);
                Notify("Attachment Removed", $"Removed \"{attachment.FileName}\".", InfoBarSeverity.Informational);
                return true;
            }
            catch (Exception ex)
            {
                record.Attachments.Insert(Math.Clamp(index, 0, record.Attachments.Count), attachment);
                Notify("Remove Failed", $"Could not remove attachment: {ex.Message}", InfoBarSeverity.Error);
                return false;
            }
        }

        /// <summary>
        /// Marks the follow-up reminder on <paramref name="record"/> as dismissed without deleting the historical record.
        /// </summary>
        /// <param name="vehicle">The parent vehicle.</param>
        /// <param name="record">The record whose reminder should be dismissed.</param>
        /// <returns><c>true</c> if saved successfully; otherwise <c>false</c>.</returns>
        public async Task<bool> DismissReminderAsync(Vehicle vehicle, VehicleMaintenanceRecord record)
        {
            record.IsReminderDismissed = true;
            try
            {
                await _historyStore.SaveAsync(Vehicles.ToList());
                DataChanged?.Invoke(this, EventArgs.Empty);
                Notify("Reminder Dismissed", $"Dismissed reminder for \"{record.MaintenancePerformed}\".", InfoBarSeverity.Informational);
                return true;
            }
            catch (Exception ex)
            {
                record.IsReminderDismissed = false;
                Notify("Save Failed", $"Could not dismiss reminder: {ex.Message}", InfoBarSeverity.Error);
                return false;
            }
        }

        /// <summary>
        /// Persists updated application settings and notifies all listening views to refresh formatting and theme.
        /// </summary>
        /// <param name="updatedSettings">The new settings object to save.</param>
        public async Task SaveSettingsAsync(AppSettings updatedSettings)
        {
            Settings = updatedSettings;
            try
            {
                await _settingsService.SaveAsync(Settings);
                SettingsChanged?.Invoke(this, EventArgs.Empty);
                DataChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                Notify("Settings Error", $"Could not save preferences: {ex.Message}", InfoBarSeverity.Error);
            }
        }

        /// <summary>
        /// Writes a complete JSON backup copy of all vehicles and records to <paramref name="targetPath"/>.
        /// </summary>
        /// <param name="targetPath">Destination path selected by the user.</param>
        public async Task ExportBackupAsync(string targetPath)
        {
            await _historyStore.SaveToFileAsync(targetPath, Vehicles.ToList());
            Notify("Backup Saved", $"Exported {Vehicles.Count} vehicles to JSON backup.", InfoBarSeverity.Success);
        }

        /// <summary>
        /// Imports vehicles from a JSON backup file, either merging alongside existing vehicles or replacing the garage.
        /// </summary>
        /// <param name="sourcePath">Path to the JSON backup file.</param>
        /// <param name="replaceExisting">When <c>true</c>, replaces all current vehicles; otherwise merges and deduplicates IDs.</param>
        /// <returns>The number of vehicles imported.</returns>
        public async Task<int> ImportBackupAsync(string sourcePath, bool replaceExisting)
        {
            List<Vehicle> imported = await _historyStore.LoadFromFileAsync(sourcePath);
            if (imported.Count == 0)
            {
                Notify("Nothing Imported", "The selected file did not contain any valid vehicle records.", InfoBarSeverity.Warning);
                return 0;
            }

            if (replaceExisting)
            {
                Vehicles.Clear();
                foreach (Vehicle v in imported)
                {
                    Vehicles.Add(v);
                }
            }
            else
            {
                // Regenerate colliding vehicle IDs during merge so existing vehicles remain unaffected.
                var existingIds = Vehicles.Select(v => v.Id).ToHashSet();
                foreach (Vehicle v in imported)
                {
                    if (existingIds.Contains(v.Id))
                    {
                        v.Id = Guid.NewGuid();
                    }
                    Vehicles.Add(v);
                }
            }

            SortVehiclesInPlace();
            SelectedVehicle ??= Vehicles.FirstOrDefault();
            await _historyStore.SaveAsync(Vehicles.ToList());
            DataChanged?.Invoke(this, EventArgs.Empty);
            Notify("Import Complete", $"Imported {imported.Count} {(imported.Count == 1 ? "vehicle" : "vehicles")}.", InfoBarSeverity.Success);
            return imported.Count;
        }

        /// <summary>
        /// Appends the built-in sample fleet (<see cref="SampleDataProvider"/>) to the garage and saves immediately.
        /// </summary>
        public async Task LoadSampleDataAsync()
        {
            List<Vehicle> samples = SampleDataProvider.CreateSampleFleet();
            foreach (Vehicle v in samples)
            {
                Vehicles.Add(v);
            }

            SortVehiclesInPlace();
            SelectedVehicle = Vehicles.FirstOrDefault();
            await _historyStore.SaveAsync(Vehicles.ToList());
            DataChanged?.Invoke(this, EventArgs.Empty);
            Notify("Sample Garage Loaded", $"Added {samples.Count} sample vehicles with maintenance history.", InfoBarSeverity.Success);
        }

        /// <summary>
        /// Removes every vehicle, maintenance record, and managed attachment file from the garage.
        /// </summary>
        public async Task ClearAllDataAsync()
        {
            var allAttachments = Vehicles
                .SelectMany(v => v.MaintenanceRecords)
                .SelectMany(r => r.Attachments)
                .ToList();

            Vehicles.Clear();
            SelectedVehicle = null;
            await _historyStore.SaveAsync(Vehicles.ToList());
            _attachmentStorage.DeleteAttachmentFiles(allAttachments);
            DataChanged?.Invoke(this, EventArgs.Empty);
            Notify("Garage Cleared", "All vehicles and maintenance records have been removed.", InfoBarSeverity.Informational);
        }

        /// <summary>
        /// Collects distinct service provider/shop names from existing maintenance history to power autocomplete suggestions.
        /// Always ensures <c>"DIY / Self"</c> is offered as an option.
        /// </summary>
        /// <returns>Sorted list of known service provider names.</returns>
        public List<string> GetKnownServiceProviders()
        {
            var providers = Vehicles
                .SelectMany(v => v.MaintenanceRecords)
                .Select(r => r.ServiceProvider?.Trim())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Cast<string>()
                .OrderBy(s => s)
                .ToList();

            if (!providers.Any(p => string.Equals(p, "DIY / Self", StringComparison.OrdinalIgnoreCase)))
            {
                providers.Insert(0, "DIY / Self");
            }

            return providers;
        }

        /// <summary>
        /// Evaluates all active (non-dismissed) service reminders against today's date and each vehicle's latest odometer,
        /// classifying each item as <see cref="ReminderUrgency.Overdue"/>, <see cref="ReminderUrgency.DueSoon"/>, or
        /// <see cref="ReminderUrgency.Scheduled"/>.
        /// </summary>
        /// <param name="filterVehicle">Optional vehicle filter; pass <c>null</c> to evaluate the entire fleet.</param>
        /// <returns>Reminders sorted by urgency priority and then earliest due date.</returns>
        public List<MaintenanceReminderItem> GetActiveReminders(Vehicle? filterVehicle = null)
        {
            DateTime today = DateTime.Today;
            // Near-term warning window: 30 days or 1,000 mi (1,600 km).
            int soonDistanceThreshold = Settings.DistanceUnit == DistanceUnit.Miles ? 1000 : 1600;
            string unit = Settings.DistanceUnitShort;
            IEnumerable<Vehicle> scope = filterVehicle is not null ? new[] { filterVehicle } : Vehicles;

            var list = new List<MaintenanceReminderItem>();

            foreach (Vehicle vehicle in scope)
            {
                int currentOdo = vehicle.LatestMileage;

                foreach (VehicleMaintenanceRecord record in vehicle.MaintenanceRecords.Where(r => r.HasReminder))
                {
                    bool overdue = false;
                    bool dueSoon = false;
                    var parts = new List<string>();

                    // Evaluate calendar due date trigger.
                    if (record.NextDueDate.HasValue)
                    {
                        int daysLeft = (record.NextDueDate.Value.Date - today).Days;
                        if (daysLeft < 0)
                        {
                            overdue = true;
                            parts.Add($"{Math.Abs(daysLeft)}d overdue ({record.NextDueDate.Value:MMM d, yyyy})");
                        }
                        else if (daysLeft == 0)
                        {
                            overdue = true;
                            parts.Add("Due today");
                        }
                        else if (daysLeft <= 30)
                        {
                            dueSoon = true;
                            parts.Add($"In {daysLeft}d ({record.NextDueDate.Value:MMM d, yyyy})");
                        }
                        else
                        {
                            parts.Add($"Due {record.NextDueDate.Value:MMM d, yyyy}");
                        }
                    }

                    // Evaluate odometer due target trigger (whichever trigger is more urgent wins).
                    if (record.NextDueMileage.HasValue)
                    {
                        int remaining = record.NextDueMileage.Value - currentOdo;
                        if (remaining <= 0)
                        {
                            overdue = true;
                            parts.Add($"{Math.Abs(remaining):N0} {unit} past {record.NextDueMileage.Value:N0} {unit}");
                        }
                        else if (remaining <= soonDistanceThreshold)
                        {
                            dueSoon = true;
                            parts.Add($"In {remaining:N0} {unit} (at {record.NextDueMileage.Value:N0} {unit})");
                        }
                        else
                        {
                            parts.Add($"At {record.NextDueMileage.Value:N0} {unit}");
                        }
                    }

                    ReminderUrgency urgency = overdue
                        ? ReminderUrgency.Overdue
                        : (dueSoon ? ReminderUrgency.DueSoon : ReminderUrgency.Scheduled);

                    (string badge, string color) = urgency switch
                    {
                        ReminderUrgency.Overdue => ("Overdue", "#DC2626"),
                        ReminderUrgency.DueSoon => ("Due Soon", "#D97706"),
                        _ => ("Scheduled", "#059669")
                    };

                    list.Add(new MaintenanceReminderItem
                    {
                        Vehicle = vehicle,
                        SourceRecord = record,
                        Urgency = urgency,
                        DueSummary = string.Join("  •  ", parts),
                        StatusBadgeText = badge,
                        StatusHexColor = color
                    });
                }
            }

            return list
                .OrderBy(r => r.SortPriority)
                .ThenBy(r => r.SortDate)
                .ToList();
        }

        /// <summary>Re-sorts <see cref="Vehicles"/> alphabetically by <see cref="Vehicle.DisplayName"/>.</summary>
        private void SortVehiclesInPlace()
        {
            List<Vehicle> sorted = Vehicles.OrderBy(v => v.DisplayName).ToList();
            Vehicles.Clear();
            foreach (Vehicle v in sorted)
            {
                Vehicles.Add(v);
            }
        }

        /// <summary>Copies editable profile fields from <paramref name="source"/> onto <paramref name="target"/>.</summary>
        private static void ApplyVehicleMetadata(Vehicle target, Vehicle source)
        {
            target.Name = source.Name;
            target.Make = source.Make;
            target.Model = source.Model;
            target.Year = source.Year;
            target.Vin = source.Vin;
            target.LicensePlate = source.LicensePlate;
            target.Color = source.Color;
            target.Engine = source.Engine;
            target.FuelType = source.FuelType;
            target.CurrentMileage = source.CurrentMileage;
            target.PurchaseDate = source.PurchaseDate;
            target.PurchasePrice = source.PurchasePrice;
            target.Notes = source.Notes;
            target.AccentColor = source.AccentColor;
        }

        /// <summary>Copies all editable fields and cloned attachments from <paramref name="source"/> onto <paramref name="target"/>.</summary>
        private static void ApplyRecordValues(VehicleMaintenanceRecord target, VehicleMaintenanceRecord source)
        {
            target.ServiceDate = source.ServiceDate;
            target.Mileage = source.Mileage;
            target.Category = source.Category;
            target.MaintenancePerformed = source.MaintenancePerformed;
            target.Cost = source.Cost;
            target.ServiceProvider = source.ServiceProvider;
            target.PartsUsed = source.PartsUsed;
            target.Notes = source.Notes;
            target.NextDueDate = source.NextDueDate;
            target.NextDueMileage = source.NextDueMileage;
            target.IsReminderDismissed = source.IsReminderDismissed;
            target.Attachments = source.Attachments.Select(a => a.Clone()).ToList();
        }
    }
}
