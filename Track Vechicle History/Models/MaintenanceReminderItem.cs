using System;

namespace Track_Vechicle_History.Models
{
    /// <summary>
    /// Categorizes how urgently an upcoming service reminder requires attention.
    /// </summary>
    public enum ReminderUrgency
    {
        /// <summary>The due date has passed or the vehicle's odometer has reached/exceeded the due mileage.</summary>
        Overdue,
        /// <summary>Due within the near-term warning window (30 days or 1,000 mi / 1,600 km).</summary>
        DueSoon,
        /// <summary>Scheduled further into the future.</summary>
        Scheduled
    }

    /// <summary>
    /// Computed projection pairing a vehicle, its source maintenance record, and the evaluated reminder urgency.
    /// </summary>
    public sealed class MaintenanceReminderItem
    {
        /// <summary>Gets the vehicle to which this reminder applies.</summary>
        public required Vehicle Vehicle { get; init; }

        /// <summary>Gets the historical maintenance record that defined the next due date or odometer target.</summary>
        public required VehicleMaintenanceRecord SourceRecord { get; init; }

        /// <summary>Gets the evaluated urgency classification.</summary>
        public required ReminderUrgency Urgency { get; init; }

        /// <summary>Gets a human-readable summary of remaining or overdue days and/or distance.</summary>
        public required string DueSummary { get; init; }

        /// <summary>Gets the short badge caption (<c>"Overdue"</c>, <c>"Due Soon"</c>, or <c>"Scheduled"</c>).</summary>
        public required string StatusBadgeText { get; init; }

        /// <summary>Gets the semantic hex color associated with <see cref="Urgency"/>.</summary>
        public required string StatusHexColor { get; init; }

        /// <summary>
        /// Gets a numeric sort key ensuring overdue items appear before due-soon and scheduled items.
        /// </summary>
        public int SortPriority => Urgency switch
        {
            ReminderUrgency.Overdue => 0,
            ReminderUrgency.DueSoon => 1,
            _ => 2
        };

        /// <summary>
        /// Gets the secondary sort timestamp, pushing odometer-only reminders after date-based ones within the same urgency tier.
        /// </summary>
        public DateTimeOffset SortDate => SourceRecord.NextDueDate ?? DateTimeOffset.MaxValue;
    }
}
