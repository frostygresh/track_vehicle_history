using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Track_Vechicle_History.Models;

namespace Track_Vechicle_History.Services
{
    /// <summary>
    /// Exports vehicle maintenance records to RFC-4180 compliant UTF-8 CSV spreadsheets
    /// compatible with Microsoft Excel and Google Sheets.
    /// </summary>
    public class CsvExportService
    {
        /// <summary>
        /// Writes all maintenance records for the supplied vehicles into a CSV file at <paramref name="filePath"/>.
        /// </summary>
        /// <param name="vehicles">The vehicles whose maintenance records should be exported.</param>
        /// <param name="filePath">Destination path for the generated <c>.csv</c> file.</param>
        /// <param name="unit">Active distance unit used in the odometer column headers.</param>
        public async Task ExportAsync(IEnumerable<Vehicle> vehicles, string filePath, DistanceUnit unit)
        {
            string? directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string unitShort = unit == DistanceUnit.Miles ? "mi" : "km";
            var sb = new StringBuilder();
            sb.AppendLine($"Vehicle,Year,Make,Model,VIN,License Plate,Service Date,Odometer ({unitShort}),Category,Maintenance Performed,Cost,Service Provider,Parts Used,Notes,Attachments,Next Due Date,Next Due Odometer ({unitShort})");

            // Order vehicles alphabetically and each vehicle's history newest-first for consistent spreadsheet output.
            foreach (Vehicle vehicle in vehicles.OrderBy(v => v.DisplayName))
            {
                foreach (VehicleMaintenanceRecord record in vehicle.MaintenanceRecords.OrderByDescending(r => r.ServiceDate))
                {
                    string[] columns =
                    {
                        Escape(vehicle.Name),
                        vehicle.Year > 0 ? vehicle.Year.ToString(CultureInfo.InvariantCulture) : string.Empty,
                        Escape(vehicle.Make),
                        Escape(vehicle.Model),
                        Escape(vehicle.Vin),
                        Escape(vehicle.LicensePlate),
                        record.ServiceDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                        record.Mileage.ToString(CultureInfo.InvariantCulture),
                        Escape(record.Category),
                        Escape(record.MaintenancePerformed),
                        record.Cost.HasValue ? record.Cost.Value.ToString("F2", CultureInfo.InvariantCulture) : string.Empty,
                        Escape(record.ServiceProvider),
                        Escape(record.PartsUsed),
                        Escape(record.Notes),
                        Escape(string.Join("; ", record.Attachments.Select(a => a.FileName))),
                        record.NextDueDate.HasValue ? record.NextDueDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : string.Empty,
                        record.NextDueMileage.HasValue ? record.NextDueMileage.Value.ToString(CultureInfo.InvariantCulture) : string.Empty
                    };

                    sb.AppendLine(string.Join(",", columns));
                }
            }

            // Emit UTF-8 BOM so Microsoft Excel detects UTF-8 encoding automatically when opened directly.
            await File.WriteAllTextAsync(filePath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        }

        /// <summary>
        /// Escapes a CSV field according to RFC 4180 by wrapping fields containing commas, quotes, or newlines
        /// in double quotes and doubling any embedded double quotes.
        /// </summary>
        /// <param name="value">The raw column value.</param>
        /// <returns>The safely escaped CSV field text.</returns>
        private static string Escape(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            bool needsQuotes = value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r');
            if (!needsQuotes)
            {
                return value;
            }

            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
    }
}
