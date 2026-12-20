using System.Collections.Generic;
using System.Text.Json.Serialization;
using Track_Vehicle_History.Models;

namespace Track_Vehicle_History.Services
{
    /// <summary>
    /// Compile-time <c>System.Text.Json</c> source-generation context for all persisted data models.
    /// Avoids reflection-based serialization so trimmed Release builds remain safe and warning-free.
    /// </summary>
    [JsonSourceGenerationOptions(
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        UseStringEnumConverter = true)]
    [JsonSerializable(typeof(List<Vehicle>))]
    [JsonSerializable(typeof(List<VehicleMaintenanceRecord>))]
    [JsonSerializable(typeof(MaintenanceAttachment))]
    [JsonSerializable(typeof(AppSettings))]
    [JsonSerializable(typeof(NhtsaVinDecodeResponse))]
    internal partial class AppJsonContext : JsonSerializerContext
    {
    }
}
