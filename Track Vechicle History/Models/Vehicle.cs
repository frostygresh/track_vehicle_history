using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Track_Vechicle_History.Models
{
    /// <summary>
    /// Represents a single tracked vehicle in the user's garage along with its complete maintenance history.
    /// </summary>
    public class Vehicle
    {
        /// <summary>Gets or sets the stable unique identifier for this vehicle.</summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>Gets or sets the user-assigned nickname (e.g., <c>"Daily Truck"</c>).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the manufacturer/make (e.g., <c>"Ford"</c>).</summary>
        public string Make { get; set; } = string.Empty;

        /// <summary>Gets or sets the model and optional trim (e.g., <c>"F-150 Lariat"</c>).</summary>
        public string Model { get; set; } = string.Empty;

        /// <summary>Gets or sets the model year, or <c>0</c> if unspecified.</summary>
        public int Year { get; set; }

        /// <summary>Gets or sets the optional 17-character Vehicle Identification Number (VIN).</summary>
        public string Vin { get; set; } = string.Empty;

        /// <summary>Gets or sets the optional license plate number.</summary>
        public string LicensePlate { get; set; } = string.Empty;

        /// <summary>Gets or sets the optional exterior color description.</summary>
        public string Color { get; set; } = string.Empty;

        /// <summary>Gets or sets the optional engine or drivetrain description.</summary>
        public string Engine { get; set; } = string.Empty;

        /// <summary>Gets or sets the fuel or powertrain type (defaults to <c>"Gasoline"</c>).</summary>
        public string FuelType { get; set; } = "Gasoline";

        /// <summary>Gets or sets the latest known odometer reading, updated automatically when higher-mileage services are logged.</summary>
        public int? CurrentMileage { get; set; }

        /// <summary>Gets or sets the optional date the vehicle was acquired.</summary>
        public DateTimeOffset? PurchaseDate { get; set; }

        /// <summary>Gets or sets the optional purchase price.</summary>
        public decimal? PurchasePrice { get; set; }

        /// <summary>Gets or sets freeform vehicle reference notes (oil spec, tire size, warranty info, etc.).</summary>
        public string Notes { get; set; } = string.Empty;

        /// <summary>Gets or sets the visual tag color name from <see cref="MaintenanceCategories.VehicleAccentColors"/>.</summary>
        public string AccentColor { get; set; } = "Ocean Blue";

        /// <summary>Gets or sets the collection of maintenance records associated with this vehicle.</summary>
        public List<VehicleMaintenanceRecord> MaintenanceRecords { get; set; } = new();

        /// <summary>
        /// Gets a combined <c>"Year Make Model"</c> string omitting any blank segments.
        /// </summary>
        [JsonIgnore]
        public string YearMakeModel
        {
            get
            {
                string yearPrefix = Year > 0 ? $"{Year} " : string.Empty;
                string makeModel = $"{Make} {Model}".Trim();
                return $"{yearPrefix}{makeModel}".Trim();
            }
        }

        /// <summary>
        /// Gets a friendly title combining <see cref="Name"/> and <see cref="YearMakeModel"/> for dropdowns, headers, and reports.
        /// </summary>
        [JsonIgnore]
        public string DisplayName
        {
            get
            {
                string subtitle = YearMakeModel;
                if (string.IsNullOrWhiteSpace(Name))
                {
                    return string.IsNullOrWhiteSpace(subtitle) ? "Unnamed Vehicle" : subtitle;
                }

                return string.IsNullOrWhiteSpace(subtitle) ? Name : $"{Name} — {subtitle}";
            }
        }

        /// <summary>
        /// Gets the highest odometer reading across <see cref="CurrentMileage"/> and all logged <see cref="MaintenanceRecords"/>.
        /// </summary>
        [JsonIgnore]
        public int LatestMileage
        {
            get
            {
                int maxRecord = MaintenanceRecords.Count > 0 ? MaintenanceRecords.Max(r => r.Mileage) : 0;
                return Math.Max(CurrentMileage ?? 0, maxRecord);
            }
        }

        /// <summary>Gets the cumulative cost of all maintenance records that specify a cost.</summary>
        [JsonIgnore]
        public decimal TotalMaintenanceCost => MaintenanceRecords.Sum(r => r.Cost ?? 0m);

        /// <summary>Gets the most recent service date logged for this vehicle, or <c>null</c> if no records exist.</summary>
        [JsonIgnore]
        public DateTimeOffset? LastServiceDate => MaintenanceRecords.Count > 0
            ? MaintenanceRecords.Max(r => r.ServiceDate)
            : null;

        /// <summary>Gets the resolved hex color corresponding to <see cref="AccentColor"/>.</summary>
        [JsonIgnore]
        public string AccentHex => MaintenanceCategories.ResolveVehicleAccentHex(AccentColor);

        /// <summary>
        /// Creates a copy of the vehicle's profile metadata without cloning <see cref="MaintenanceRecords"/>.
        /// Used for editing dialogs and rollback snapshots during persistence operations.
        /// </summary>
        /// <returns>A new <see cref="Vehicle"/> containing identical profile fields.</returns>
        public Vehicle CloneMetadata()
        {
            return new Vehicle
            {
                Id = Id,
                Name = Name,
                Make = Make,
                Model = Model,
                Year = Year,
                Vin = Vin,
                LicensePlate = LicensePlate,
                Color = Color,
                Engine = Engine,
                FuelType = FuelType,
                CurrentMileage = CurrentMileage,
                PurchaseDate = PurchaseDate,
                PurchasePrice = PurchasePrice,
                Notes = Notes,
                AccentColor = AccentColor
            };
        }
    }
}
