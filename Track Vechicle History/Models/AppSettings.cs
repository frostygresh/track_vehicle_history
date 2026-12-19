using System;

namespace Track_Vechicle_History.Models
{
    /// <summary>
    /// User-selectable application visual theme modes.
    /// </summary>
    public enum AppThemePreference
    {
        /// <summary>Follow the active Windows light/dark system theme.</summary>
        System,
        /// <summary>Always render the application in Light theme.</summary>
        Light,
        /// <summary>Always render the application in Dark theme.</summary>
        Dark
    }

    /// <summary>
    /// Preferred unit for displaying odometer readings and service distance intervals.
    /// </summary>
    public enum DistanceUnit
    {
        /// <summary>Imperial miles (mi).</summary>
        Miles,
        /// <summary>Metric kilometers (km).</summary>
        Kilometers
    }

    /// <summary>
    /// Persistent user preferences stored in <c>app-settings.json</c>.
    /// </summary>
    public class AppSettings
    {
        /// <summary>Gets or sets the preferred application color theme.</summary>
        public AppThemePreference Theme { get; set; } = AppThemePreference.System;

        /// <summary>Gets or sets the preferred distance unit for odometer values and intervals.</summary>
        public DistanceUnit DistanceUnit { get; set; } = DistanceUnit.Miles;

        /// <summary>Gets or sets whether newly generated PDF reports open automatically in the default viewer.</summary>
        public bool OpenPdfAfterExport { get; set; } = true;

        /// <summary>Gets or sets whether the user has accepted the GNU GPL v3.0 license notice.</summary>
        public bool HasAcceptedLicense { get; set; }

        /// <summary>Gets or sets the timestamp when the user accepted the GNU GPL v3.0 license.</summary>
        public DateTimeOffset? AcceptedLicenseAt { get; set; }

        /// <summary>Gets the short unit abbreviation (<c>"mi"</c> or <c>"km"</c>).</summary>
        public string DistanceUnitShort => DistanceUnit == DistanceUnit.Miles ? "mi" : "km";

        /// <summary>Gets the human-readable unit label (<c>"Miles"</c> or <c>"Kilometers"</c>).</summary>
        public string DistanceUnitLabel => DistanceUnit == DistanceUnit.Miles ? "Miles" : "Kilometers";

        /// <summary>
        /// Formats an integer odometer or interval value with thousands separators and the active unit suffix.
        /// </summary>
        /// <param name="value">The distance value to format.</param>
        /// <returns>A formatted string such as <c>"48,120 mi"</c>.</returns>
        public string FormatDistance(int value) => $"{value:N0} {DistanceUnitShort}";
    }
}
