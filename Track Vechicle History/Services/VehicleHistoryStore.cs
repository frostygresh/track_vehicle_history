using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Track_Vechicle_History.Models;

namespace Track_Vechicle_History.Services
{
    /// <summary>
    /// Handles reading, writing, and migrating the garage vehicle history JSON file.
    /// Uses source-generated serialization, atomic writes, and automatic migration for legacy single-list JSON formats.
    /// </summary>
    public class VehicleHistoryStore
    {
        private readonly string _filePath;

        /// <summary>
        /// Initializes a new instance of <see cref="VehicleHistoryStore"/>.
        /// </summary>
        /// <param name="filePath">
        /// Optional custom file path; defaults to <see cref="AppStoragePaths.HistoryFilePath"/>.
        /// </param>
        public VehicleHistoryStore(string? filePath = null)
        {
            _filePath = string.IsNullOrWhiteSpace(filePath)
                ? AppStoragePaths.HistoryFilePath
                : filePath;
        }

        /// <summary>Gets the full filesystem path to the managed history JSON file.</summary>
        public string FilePath => _filePath;

        /// <summary>
        /// Loads all vehicles and maintenance records from the default <see cref="FilePath"/>.
        /// </summary>
        /// <returns>The loaded list of vehicles, or an empty list if no file exists yet.</returns>
        public async Task<List<Vehicle>> LoadAsync()
        {
            return await LoadFromFileAsync(_filePath);
        }

        /// <summary>
        /// Loads vehicles from an arbitrary JSON file path, transparently supporting both the current
        /// multi-vehicle schema and legacy flat maintenance record arrays.
        /// </summary>
        /// <param name="path">Full path to the JSON file to read.</param>
        /// <returns>A normalized list of vehicles.</returns>
        public async Task<List<Vehicle>> LoadFromFileAsync(string path)
        {
            if (!File.Exists(path))
            {
                return new List<Vehicle>();
            }

            string json = await File.ReadAllTextAsync(path);
            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<Vehicle>();
            }

            List<Vehicle>? vehicles = null;
            try
            {
                vehicles = JsonSerializer.Deserialize(json, AppJsonContext.Default.ListVehicle);
            }
            catch (JsonException)
            {
                // Fall through to legacy flat record array deserialization below.
            }

            // Confirm the parsed objects actually contain vehicle data (a legacy flat record array would
            // otherwise deserialize into blank Vehicle shells because all properties are optional).
            if (vehicles is { Count: > 0 } && vehicles.Any(v => !string.IsNullOrWhiteSpace(v.Name) || !string.IsNullOrWhiteSpace(v.Make) || !string.IsNullOrWhiteSpace(v.Model) || v.MaintenanceRecords.Count > 0))
            {
                NormalizeLoadedData(vehicles);
                return vehicles;
            }

            try
            {
                // Legacy v1 format: root JSON array of flat VehicleMaintenanceRecord items without a parent Vehicle.
                List<VehicleMaintenanceRecord>? legacyRecords = JsonSerializer.Deserialize(json, AppJsonContext.Default.ListVehicleMaintenanceRecord);
                if (legacyRecords is { Count: > 0 } && legacyRecords.Any(r => !string.IsNullOrWhiteSpace(r.MaintenancePerformed)))
                {
                    var migrated = new List<Vehicle>
                    {
                        new()
                        {
                            Name = "Imported Vehicle",
                            MaintenanceRecords = legacyRecords
                        }
                    };
                    NormalizeLoadedData(migrated);
                    return migrated;
                }
            }
            catch (JsonException)
            {
                // Unrecognized JSON payload; return empty list so caller can alert user gracefully.
            }

            return new List<Vehicle>();
        }

        /// <summary>
        /// Persists the provided vehicle collection to the default <see cref="FilePath"/>.
        /// </summary>
        /// <param name="vehicles">The current vehicles to save.</param>
        public async Task SaveAsync(IReadOnlyCollection<Vehicle> vehicles)
        {
            await SaveToFileAsync(_filePath, vehicles);
        }

        /// <summary>
        /// Atomically serializes <paramref name="vehicles"/> to <paramref name="targetPath"/> by writing to
        /// a sibling temporary file first and replacing the destination only after serialization succeeds.
        /// </summary>
        /// <param name="targetPath">Destination path for the JSON file.</param>
        /// <param name="vehicles">The vehicles to serialize.</param>
        public async Task SaveToFileAsync(string targetPath, IReadOnlyCollection<Vehicle> vehicles)
        {
            string? directory = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string tempPath = $"{targetPath}.{Guid.NewGuid():N}.tmp";
            try
            {
                await using (FileStream stream = File.Create(tempPath))
                {
                    List<Vehicle> payload = vehicles is List<Vehicle> list ? list : vehicles.ToList();
                    await JsonSerializer.SerializeAsync(stream, payload, AppJsonContext.Default.ListVehicle);
                }

                // Atomic move guarantees the target file is never left truncated on crash or I/O error.
                File.Move(tempPath, targetPath, overwrite: true);
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    try { File.Delete(tempPath); } catch { /* Best-effort cleanup of temp file */ }
                }
            }
        }

        /// <summary>
        /// Backfills missing identifiers, default display properties, non-null collections, and inferred
        /// categories on vehicles loaded from older schema versions.
        /// </summary>
        /// <param name="vehicles">The deserialized vehicles to normalize in place.</param>
        private static void NormalizeLoadedData(List<Vehicle> vehicles)
        {
            foreach (Vehicle vehicle in vehicles)
            {
                if (vehicle.Id == Guid.Empty)
                {
                    vehicle.Id = Guid.NewGuid();
                }

                vehicle.MaintenanceRecords ??= new List<VehicleMaintenanceRecord>();

                if (string.IsNullOrWhiteSpace(vehicle.AccentColor))
                {
                    vehicle.AccentColor = "Ocean Blue";
                }

                if (string.IsNullOrWhiteSpace(vehicle.FuelType))
                {
                    vehicle.FuelType = "Gasoline";
                }

                foreach (VehicleMaintenanceRecord record in vehicle.MaintenanceRecords)
                {
                    if (record.Id == Guid.Empty)
                    {
                        record.Id = Guid.NewGuid();
                    }

                    // Records created before categories existed deserialize with an empty string; infer one from the description.
                    if (string.IsNullOrWhiteSpace(record.Category))
                    {
                        record.Category = InferCategoryFromWork(record.MaintenancePerformed);
                    }

                    record.Attachments ??= new List<MaintenanceAttachment>();
                    foreach (MaintenanceAttachment attachment in record.Attachments)
                    {
                        if (attachment.Id == Guid.Empty)
                        {
                            attachment.Id = Guid.NewGuid();
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Maps a free-text maintenance description from a legacy record to the closest standard category.
        /// </summary>
        /// <param name="work">The maintenance work description.</param>
        /// <returns>A category name from <see cref="MaintenanceCategories.Names"/>.</returns>
        private static string InferCategoryFromWork(string? work)
        {
            if (string.IsNullOrWhiteSpace(work))
            {
                return "General";
            }

            string lower = work.ToLowerInvariant();
            if (lower.Contains("oil") || lower.Contains("fluid") || lower.Contains("transmission") || lower.Contains("differential"))
            {
                return "Oil & Fluids";
            }

            if (lower.Contains("tire") || lower.Contains("wheel") || lower.Contains("rotation") || lower.Contains("balance"))
            {
                return "Tires & Wheels";
            }

            if (lower.Contains("brake") || lower.Contains("rotor") || lower.Contains("caliper"))
            {
                return "Brakes";
            }

            if (lower.Contains("battery") || lower.Contains("alternator") || lower.Contains("starter") || lower.Contains("bulb") || lower.Contains("headlight"))
            {
                return "Battery & Electrical";
            }

            if (lower.Contains("filter"))
            {
                return "Filters";
            }

            if (lower.Contains("inspect") || lower.Contains("emission") || lower.Contains("smog"))
            {
                return "Inspection & Emissions";
            }

            if (lower.Contains("align") || lower.Contains("strut") || lower.Contains("shock") || lower.Contains("suspension") || lower.Contains("tie rod"))
            {
                return "Suspension & Steering";
            }

            if (lower.Contains("coolant") || lower.Contains("radiator") || lower.Contains("a/c") || lower.Contains("ac ") || lower.Contains("hvac"))
            {
                return "HVAC & Cooling";
            }

            if (lower.Contains("spark") || lower.Contains("belt") || lower.Contains("engine") || lower.Contains("timing"))
            {
                return "Engine & Drivetrain";
            }

            if (lower.Contains("wiper") || lower.Contains("paint") || lower.Contains("wash") || lower.Contains("detail") || lower.Contains("glass") || lower.Contains("windshield"))
            {
                return "Body & Exterior";
            }

            return "General";
        }
    }
}
