using System;
using System.Collections.Generic;
using System.Linq;

namespace Track_Vechicle_History.Models
{
    /// <summary>
    /// Defines a quick-fill maintenance service template with optional default reminder intervals.
    /// </summary>
    /// <param name="Title">Default service description populated into the maintenance title box.</param>
    /// <param name="Category">Matching maintenance category name from <see cref="MaintenanceCategories.Names"/>.</param>
    /// <param name="DefaultIntervalMiles">Optional mileage interval (in miles) used to suggest the next due odometer.</param>
    /// <param name="DefaultIntervalMonths">Optional calendar interval (in months) used to suggest the next due date.</param>
    public sealed record ServicePreset(string Title, string Category, int? DefaultIntervalMiles, int? DefaultIntervalMonths);

    /// <summary>
    /// Visual presentation metadata (display name, accent color hex, and Fluent icon glyph) for a category or vehicle tag.
    /// </summary>
    /// <param name="Name">Human-readable label.</param>
    /// <param name="HexColor">6-digit RGB hex color string prefixed with <c>#</c>.</param>
    /// <param name="Glyph">Unicode glyph from Segoe Fluent Icons.</param>
    public sealed record CategoryMetadata(string Name, string HexColor, string Glyph);

    /// <summary>
    /// Central catalog of maintenance categories, fuel types, vehicle accent colors, and quick service presets.
    /// </summary>
    public static class MaintenanceCategories
    {
        /// <summary>
        /// Complete list of supported maintenance categories and their visual badges.
        /// The final entry (<c>"General"</c>) acts as the default fallback.
        /// </summary>
        public static readonly IReadOnlyList<CategoryMetadata> All = new List<CategoryMetadata>
        {
            new("Oil & Fluids", "#D97706", "\uE81E"),
            new("Tires & Wheels", "#2563EB", "\uE91B"),
            new("Brakes", "#DC2626", "\uE7BA"),
            new("Engine & Drivetrain", "#7C3AED", "\uE90F"),
            new("Battery & Electrical", "#059669", "\uE945"),
            new("Filters", "#0891B2", "\uE71C"),
            new("Inspection & Emissions", "#4F46E5", "\uE73E"),
            new("Suspension & Steering", "#EA580C", "\uE7B5"),
            new("HVAC & Cooling", "#0284C7", "\uE9CA"),
            new("Body & Exterior", "#DB2777", "\uE804"),
            new("General", "#64748B", "\uE71D")
        };

        /// <summary>Ordered list of category names suitable for binding to filter and form combo boxes.</summary>
        public static readonly IReadOnlyList<string> Names = All.Select(c => c.Name).ToList();

        /// <summary>Standard powertrain/fuel types offered in the vehicle editor.</summary>
        public static readonly IReadOnlyList<string> FuelTypes = new List<string>
        {
            "Gasoline",
            "Diesel",
            "Hybrid",
            "Plug-in Hybrid",
            "Electric",
            "Flex Fuel",
            "Other"
        };

        /// <summary>Preset color tags used to visually distinguish vehicles on cards, banners, and PDF headers.</summary>
        public static readonly IReadOnlyList<CategoryMetadata> VehicleAccentColors = new List<CategoryMetadata>
        {
            new("Ocean Blue", "#2563EB", "\uE804"),
            new("Crimson Red", "#DC2626", "\uE804"),
            new("Emerald", "#059669", "\uE804"),
            new("Amber Gold", "#D97706", "\uE804"),
            new("Royal Purple", "#7C3AED", "\uE804"),
            new("Teal", "#0D9488", "\uE804"),
            new("Slate", "#475569", "\uE804")
        };

        /// <summary>Common maintenance tasks offered as one-click auto-fill presets when logging a service.</summary>
        public static readonly IReadOnlyList<ServicePreset> QuickPresets = new List<ServicePreset>
        {
            new("Oil & Filter Change", "Oil & Fluids", 5000, 6),
            new("Tire Rotation & Balance", "Tires & Wheels", 6000, 6),
            new("Brake Pad Replacement", "Brakes", 40000, null),
            new("Engine Air Filter", "Filters", 15000, 12),
            new("Cabin Air Filter", "Filters", 15000, 12),
            new("Battery Replacement", "Battery & Electrical", null, 36),
            new("Transmission Fluid Service", "Oil & Fluids", 60000, null),
            new("Coolant Flush", "HVAC & Cooling", 60000, 36),
            new("Wheel Alignment", "Suspension & Steering", 15000, 12),
            new("State Safety / Emissions Inspection", "Inspection & Emissions", null, 12),
            new("Wiper Blade Replacement", "Body & Exterior", null, 12),
            new("Spark Plug Replacement", "Engine & Drivetrain", 60000, null)
        };

        /// <summary>
        /// Looks up visual metadata for the specified category name, falling back to <c>"General"</c> if unrecognized.
        /// </summary>
        /// <param name="categoryName">The maintenance category name to look up.</param>
        /// <returns>The matching <see cref="CategoryMetadata"/> entry.</returns>
        public static CategoryMetadata GetMetadata(string? categoryName)
        {
            if (string.IsNullOrWhiteSpace(categoryName))
            {
                return All[^1];
            }

            return All.FirstOrDefault(c => string.Equals(c.Name, categoryName, StringComparison.OrdinalIgnoreCase))
                ?? All[^1];
        }

        /// <summary>
        /// Resolves a vehicle accent color name (e.g., <c>"Emerald"</c>) or direct hex literal to a valid hex color string.
        /// </summary>
        /// <param name="accentNameOrHex">The stored color tag name or hex code.</param>
        /// <returns>A 6-digit hex color string starting with <c>#</c>.</returns>
        public static string ResolveVehicleAccentHex(string? accentNameOrHex)
        {
            if (string.IsNullOrWhiteSpace(accentNameOrHex))
            {
                return VehicleAccentColors[0].HexColor;
            }

            // Allow raw hex overrides if stored directly in custom JSON files.
            if (accentNameOrHex.StartsWith('#'))
            {
                return accentNameOrHex;
            }

            return VehicleAccentColors.FirstOrDefault(c => string.Equals(c.Name, accentNameOrHex, StringComparison.OrdinalIgnoreCase))?.HexColor
                ?? VehicleAccentColors[0].HexColor;
        }
    }
}
