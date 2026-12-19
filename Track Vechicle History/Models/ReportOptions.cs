using System;

namespace Track_Vechicle_History.Models
{
    /// <summary>
    /// Configuration flags and date bounds controlling which sections appear in generated PDF maintenance reports.
    /// </summary>
    public sealed class ReportOptions
    {
        /// <summary>Gets or sets whether to render the vehicle profile specifications block (VIN, plate, engine, etc.).</summary>
        public bool IncludeVehicleSpecs { get; set; } = true;

        /// <summary>Gets or sets whether to render the top KPI summary strip (records, odometer, spend, average cost).</summary>
        public bool IncludeCostSummary { get; set; } = true;

        /// <summary>Gets or sets whether to render the horizontal spend-by-category breakdown chart.</summary>
        public bool IncludeCategoryBreakdown { get; set; } = true;

        /// <summary>Gets or sets whether to include parts used, service notes, and attached document names in each row.</summary>
        public bool IncludeNotesAndParts { get; set; } = true;

        /// <summary>Gets or sets whether to include the upcoming/overdue maintenance callout section.</summary>
        public bool IncludeUpcomingReminders { get; set; } = true;

        /// <summary>Gets or sets an optional inclusive lower bound for filtering maintenance records by service date.</summary>
        public DateTimeOffset? StartDate { get; set; }

        /// <summary>Gets or sets an optional inclusive upper bound for filtering maintenance records by service date.</summary>
        public DateTimeOffset? EndDate { get; set; }

        /// <summary>Gets or sets the distance unit label used in odometer columns and summaries.</summary>
        public DistanceUnit DistanceUnit { get; set; } = DistanceUnit.Miles;

        /// <summary>Gets the short abbreviation (<c>"mi"</c> or <c>"km"</c>) for <see cref="DistanceUnit"/>.</summary>
        public string DistanceUnitShort => DistanceUnit == DistanceUnit.Miles ? "mi" : "km";
    }
}
