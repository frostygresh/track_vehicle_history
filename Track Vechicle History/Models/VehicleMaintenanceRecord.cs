using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Track_Vechicle_History.Models
{
    /// <summary>
    /// Represents an individual maintenance, repair, or inspection event performed on a <see cref="Vehicle"/>.
    /// </summary>
    public class VehicleMaintenanceRecord
    {
        /// <summary>Gets or sets the unique identifier for this maintenance record.</summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>Gets or sets the date the maintenance was performed.</summary>
        public DateTimeOffset ServiceDate { get; set; } = DateTimeOffset.Now;

        /// <summary>Gets or sets the odometer reading at the time of service.</summary>
        public int Mileage { get; set; }

        /// <summary>
        /// Gets or sets the maintenance category name. Left empty by default so deserialization of
        /// legacy JSON records without a category field triggers automatic category inference on load.
        /// </summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>Gets or sets a concise description of the work performed.</summary>
        public string MaintenancePerformed { get; set; } = string.Empty;

        /// <summary>Gets or sets the optional total cost of the service.</summary>
        public decimal? Cost { get; set; }

        /// <summary>Gets or sets the optional shop, dealership, or <c>"DIY / Self"</c> label.</summary>
        public string ServiceProvider { get; set; } = string.Empty;

        /// <summary>Gets or sets optional parts, fluids, or part numbers used during the service.</summary>
        public string PartsUsed { get; set; } = string.Empty;

        /// <summary>Gets or sets additional freeform notes or shop observations.</summary>
        public string Notes { get; set; } = string.Empty;

        /// <summary>Gets or sets an optional calendar due date for the next recurring service.</summary>
        public DateTimeOffset? NextDueDate { get; set; }

        /// <summary>Gets or sets an optional odometer target for the next recurring service.</summary>
        public int? NextDueMileage { get; set; }

        /// <summary>Gets or sets whether the user has dismissed or completed the follow-up reminder on this record.</summary>
        public bool IsReminderDismissed { get; set; }

        /// <summary>Gets or sets the list of documents, invoices, or photos attached to this service record.</summary>
        public List<MaintenanceAttachment> Attachments { get; set; } = new();

        /// <summary>Gets a value indicating whether at least one document is attached to this record.</summary>
        [JsonIgnore]
        public bool HasAttachments => Attachments is { Count: > 0 };

        /// <summary>Gets a value indicating whether this record has an active, non-dismissed due date or odometer reminder.</summary>
        [JsonIgnore]
        public bool HasReminder => !IsReminderDismissed && (NextDueDate.HasValue || NextDueMileage.HasValue);

        /// <summary>Gets the accent hex color for <see cref="Category"/>.</summary>
        [JsonIgnore]
        public string CategoryHex => MaintenanceCategories.GetMetadata(Category).HexColor;

        /// <summary>Gets a friendly formatted service date (e.g., <c>"Dec 19, 2026"</c>).</summary>
        [JsonIgnore]
        public string ServiceDateDisplay => ServiceDate.ToString("MMM d, yyyy");

        /// <summary>Gets an ISO-style short service date (<c>"yyyy-MM-dd"</c>).</summary>
        [JsonIgnore]
        public string ShortDateDisplay => ServiceDate.ToString("yyyy-MM-dd");

        /// <summary>Gets the localized currency display for <see cref="Cost"/>, or an em-dash if unspecified.</summary>
        [JsonIgnore]
        public string CostDisplay => Cost.HasValue ? Cost.Value.ToString("C2") : "—";

        /// <summary>Gets the thousands-formatted odometer string without unit suffix.</summary>
        [JsonIgnore]
        public string MileageDisplay => $"{Mileage:N0}";

        /// <summary>
        /// Creates a deep copy of this record and its attachment metadata for safe editing and error rollback.
        /// </summary>
        /// <returns>A cloned <see cref="VehicleMaintenanceRecord"/> instance.</returns>
        public VehicleMaintenanceRecord Clone()
        {
            return new VehicleMaintenanceRecord
            {
                Id = Id,
                ServiceDate = ServiceDate,
                Mileage = Mileage,
                Category = Category,
                MaintenancePerformed = MaintenancePerformed,
                Cost = Cost,
                ServiceProvider = ServiceProvider,
                PartsUsed = PartsUsed,
                Notes = Notes,
                NextDueDate = NextDueDate,
                NextDueMileage = NextDueMileage,
                IsReminderDismissed = IsReminderDismissed,
                Attachments = Attachments.Select(a => a.Clone()).ToList()
            };
        }
    }
}
