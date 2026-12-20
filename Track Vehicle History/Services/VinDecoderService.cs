using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace Track_Vehicle_History.Services
{
    /// <summary>
    /// Normalized vehicle specifications decoded from a 17-character VIN via the U.S. NHTSA vPIC API.
    /// </summary>
    public sealed class VinDecodeResult
    {
        /// <summary>Gets the cleaned uppercase 17-character VIN.</summary>
        public required string NormalizedVin { get; init; }

        /// <summary>Gets the decoded model year, or <c>null</c> if not provided.</summary>
        public int? Year { get; init; }

        /// <summary>Gets the formatted manufacturer/make name (e.g., <c>"Ford"</c>, <c>"BMW"</c>).</summary>
        public string Make { get; init; } = string.Empty;

        /// <summary>Gets the model and optional trim (e.g., <c>"F-150 Lariat"</c>).</summary>
        public string Model { get; init; } = string.Empty;

        /// <summary>Gets a concise engine and drivetrain summary (e.g., <c>"3.5L V6 Turbo • 4WD"</c>).</summary>
        public string Engine { get; init; } = string.Empty;

        /// <summary>Gets the matched value from <c>MaintenanceCategories.FuelTypes</c>, or <c>null</c> if unknown.</summary>
        public string? FuelType { get; init; }

        /// <summary>Gets whether NHTSA flagged a check-digit mismatch (error code 1) while still returning partial/full data.</summary>
        public bool HasCheckDigitWarning { get; init; }

        /// <summary>Gets whether at least one meaningful vehicle attribute was decoded.</summary>
        public bool HasAnyVehicleInfo =>
            Year.HasValue
            || !string.IsNullOrWhiteSpace(Make)
            || !string.IsNullOrWhiteSpace(Model)
            || !string.IsNullOrWhiteSpace(Engine)
            || !string.IsNullOrWhiteSpace(FuelType);

        /// <summary>Gets a friendly summary title like <c>"2021 Ford F-150"</c> suitable for default vehicle naming.</summary>
        public string SuggestedName
        {
            get
            {
                string yearPart = Year.HasValue ? $"{Year.Value} " : string.Empty;
                return $"{yearPart}{Make} {Model}".Trim();
            }
        }
    }

    /// <summary>Root JSON envelope returned by the NHTSA vPIC <c>DecodeVinValuesExtended</c> endpoint.</summary>
    internal sealed class NhtsaVinDecodeResponse
    {
        public int Count { get; set; }
        public string? Message { get; set; }
        public List<NhtsaVinRecord>? Results { get; set; }
    }

    /// <summary>Subset of fields returned inside <see cref="NhtsaVinDecodeResponse.Results"/>.</summary>
    internal sealed class NhtsaVinRecord
    {
        public string? ModelYear { get; set; }
        public string? Make { get; set; }
        public string? Model { get; set; }
        public string? Trim { get; set; }
        public string? DisplacementL { get; set; }
        public string? EngineCylinders { get; set; }
        public string? EngineConfiguration { get; set; }
        public string? Turbo { get; set; }
        public string? DriveType { get; set; }
        public string? FuelTypePrimary { get; set; }
        public string? FuelTypeSecondary { get; set; }
        public string? ElectrificationLevel { get; set; }
        public string? ErrorCode { get; set; }
        public string? ErrorText { get; set; }
    }

    /// <summary>
    /// Decodes 17-character Vehicle Identification Numbers (VINs) online using the free, public
    /// U.S. NHTSA vPIC API (<c>vpic.nhtsa.dot.gov</c>).
    /// </summary>
    public static class VinDecoderService
    {
        private static readonly HttpClient HttpClient = CreateHttpClient();

        // Standard automotive make acronyms that should stay uppercase rather than Title Case.
        private static readonly HashSet<string> UppercaseMakes = new(StringComparer.OrdinalIgnoreCase)
        {
            "BMW", "GMC", "RAM", "MINI", "BYD", "MG", "TVR", "KTM", "MV", "AM", "SRT"
        };

        private static HttpClient CreateHttpClient()
        {
            var client = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(12)
            };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("VehicleHistoryTracker/1.0");
            return client;
        }

        /// <summary>
        /// Normalizes a VIN by removing spaces/hyphens and uppercasing, then checks basic 17-character syntax.
        /// </summary>
        /// <param name="rawVin">User-supplied VIN text.</param>
        /// <param name="normalizedVin">Cleaned uppercase VIN when valid.</param>
        /// <param name="validationError">User-friendly explanation when invalid.</param>
        /// <returns><c>true</c> if the VIN has 17 valid characters; otherwise <c>false</c>.</returns>
        public static bool TryValidateVin(string? rawVin, out string normalizedVin, out string validationError)
        {
            normalizedVin = new string((rawVin ?? string.Empty)
                .Trim()
                .ToUpperInvariant()
                .Where(c => !char.IsWhiteSpace(c) && c != '-')
                .ToArray());

            if (normalizedVin.Length != 17)
            {
                validationError = "Please enter a full 17-character VIN to decode vehicle details.";
                return false;
            }

            if (normalizedVin.Any(c => !char.IsAsciiLetterOrDigit(c)))
            {
                validationError = "VIN can only contain letters (A-Z) and digits (0-9).";
                return false;
            }

            if (normalizedVin.Any(c => c is 'I' or 'O' or 'Q'))
            {
                validationError = "Standard VINs never contain the letters I, O, or Q. Please double-check the VIN.";
                return false;
            }

            validationError = string.Empty;
            return true;
        }

        /// <summary>
        /// Queries the NHTSA vPIC web API to decode <paramref name="rawVin"/> into structured vehicle metadata.
        /// </summary>
        /// <param name="rawVin">The 17-character VIN to look up.</param>
        /// <param name="cancellationToken">Optional token to cancel the web request.</param>
        /// <returns>The decoded <see cref="VinDecodeResult"/>.</returns>
        public static async Task<VinDecodeResult> DecodeAsync(string rawVin, CancellationToken cancellationToken = default)
        {
            if (!TryValidateVin(rawVin, out string vin, out string validationError))
            {
                throw new ArgumentException(validationError, nameof(rawVin));
            }

            string url = $"https://vpic.nhtsa.dot.gov/api/vehicles/DecodeVinValuesExtended/{Uri.EscapeDataString(vin)}?format=json";

            using HttpResponseMessage response = await HttpClient.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            NhtsaVinDecodeResponse? payload = await JsonSerializer.DeserializeAsync(
                stream,
                AppJsonContext.Default.NhtsaVinDecodeResponse,
                cancellationToken);

            NhtsaVinRecord? record = payload?.Results?.FirstOrDefault();
            if (record is null)
            {
                throw new InvalidOperationException("NHTSA returned an empty response for this VIN.");
            }

            int? year = null;
            if (int.TryParse(CleanField(record.ModelYear), NumberStyles.None, CultureInfo.InvariantCulture, out int parsedYear)
                && parsedYear >= 1900
                && parsedYear <= 2100)
            {
                year = parsedYear;
            }

            string make = FormatMake(CleanField(record.Make));
            string model = FormatModelAndTrim(CleanField(record.Model), CleanField(record.Trim));
            string engine = FormatEngineAndDrivetrain(record);
            string? fuelType = MapFuelType(
                CleanField(record.FuelTypePrimary),
                CleanField(record.FuelTypeSecondary),
                CleanField(record.ElectrificationLevel));

            var errorCodes = (record.ErrorCode ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            bool hasCheckDigitWarning = errorCodes.Contains("1");

            var result = new VinDecodeResult
            {
                NormalizedVin = vin,
                Year = year,
                Make = make,
                Model = model,
                Engine = engine,
                FuelType = fuelType,
                HasCheckDigitWarning = hasCheckDigitWarning
            };

            if (!result.HasAnyVehicleInfo)
            {
                throw new InvalidOperationException("No vehicle details were found for this VIN. Please verify the VIN and try again.");
            }

            return result;
        }

        private static string CleanField(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            string trimmed = value.Trim();
            if (string.Equals(trimmed, "Not Applicable", StringComparison.OrdinalIgnoreCase)
                || string.Equals(trimmed, "N/A", StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            return trimmed;
        }

        private static string FormatMake(string rawMake)
        {
            if (string.IsNullOrEmpty(rawMake))
            {
                return string.Empty;
            }

            if (UppercaseMakes.Contains(rawMake))
            {
                return rawMake.ToUpperInvariant();
            }

            // Convert NHTSA's ALL-CAPS make names (e.g., "MERCEDES-BENZ", "LAND ROVER") to clean Title Case.
            bool isAllUpper = rawMake.Any(char.IsLetter) && rawMake.Where(char.IsLetter).All(char.IsUpper);
            if (!isAllUpper)
            {
                return rawMake;
            }

            string[] words = rawMake.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < words.Length; i++)
            {
                string[] hyphenParts = words[i].Split('-');
                for (int j = 0; j < hyphenParts.Length; j++)
                {
                    string part = hyphenParts[j];
                    if (UppercaseMakes.Contains(part))
                    {
                        hyphenParts[j] = part.ToUpperInvariant();
                    }
                    else if (part.Length > 0)
                    {
                        hyphenParts[j] = char.ToUpperInvariant(part[0]) + part[1..].ToLowerInvariant();
                    }
                }
                words[i] = string.Join('-', hyphenParts);
            }

            return string.Join(' ', words);
        }

        private static string FormatModelAndTrim(string model, string trim)
        {
            if (string.IsNullOrEmpty(model))
            {
                return trim;
            }

            // Skip slash-delimited ambiguous trim lists from NHTSA (e.g., "L/LE/SE/XLE").
            if (string.IsNullOrEmpty(trim)
                || trim.Contains('/')
                || model.Contains(trim, StringComparison.OrdinalIgnoreCase))
            {
                return model;
            }

            return $"{model} {trim}";
        }

        private static string FormatEngineAndDrivetrain(NhtsaVinRecord record)
        {
            var engineParts = new List<string>();

            string dispRaw = CleanField(record.DisplacementL);
            if (double.TryParse(dispRaw, NumberStyles.Float, CultureInfo.InvariantCulture, out double dispL) && dispL > 0)
            {
                engineParts.Add($"{Math.Round(dispL, 1):0.0}L");
            }

            string cylRaw = CleanField(record.EngineCylinders);
            string cfgRaw = CleanField(record.EngineConfiguration);
            if (int.TryParse(cylRaw, NumberStyles.None, CultureInfo.InvariantCulture, out int cylinders) && cylinders > 0)
            {
                string cfgPrefix = cfgRaw.ToLowerInvariant() switch
                {
                    var s when s.Contains("v-shaped") || s == "v" => "V",
                    var s when s.Contains("in-line") || s.Contains("inline") => "I",
                    var s when s.Contains("flat") || s.Contains("opposed") => "Flat-",
                    var s when s.Contains("w-shaped") => "W",
                    _ => string.Empty
                };

                engineParts.Add(string.IsNullOrEmpty(cfgPrefix) ? $"{cylinders}-Cyl" : $"{cfgPrefix}{cylinders}");
            }

            string turbo = CleanField(record.Turbo);
            if (string.Equals(turbo, "Yes", StringComparison.OrdinalIgnoreCase))
            {
                engineParts.Add("Turbo");
            }

            string engineSummary = string.Join(' ', engineParts);
            string drive = NormalizeDriveType(CleanField(record.DriveType));

            if (!string.IsNullOrEmpty(engineSummary) && !string.IsNullOrEmpty(drive))
            {
                return $"{engineSummary} • {drive}";
            }

            return !string.IsNullOrEmpty(engineSummary) ? engineSummary : drive;
        }

        private static string NormalizeDriveType(string rawDrive)
        {
            if (string.IsNullOrEmpty(rawDrive))
            {
                return string.Empty;
            }

            string lower = rawDrive.ToLowerInvariant();
            if (lower.Contains("awd") || lower.Contains("all-wheel") || lower.Contains("all wheel"))
            {
                return "AWD";
            }

            if (lower.Contains("4wd") || lower.Contains("4x4") || lower.Contains("4-wheel"))
            {
                return "4WD";
            }

            if (lower.Contains("fwd") || lower.Contains("front-wheel") || lower.Contains("front wheel"))
            {
                return "FWD";
            }

            if (lower.Contains("rwd") || lower.Contains("rear-wheel") || lower.Contains("rear wheel"))
            {
                return "RWD";
            }

            if (lower.Contains("2wd") || lower.Contains("4x2"))
            {
                return "2WD";
            }

            return rawDrive;
        }

        private static string? MapFuelType(string primary, string secondary, string electrification)
        {
            string combined = $"{primary} {secondary} {electrification}".ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(combined))
            {
                return null;
            }

            if (combined.Contains("phev") || combined.Contains("plug-in"))
            {
                return "Plug-in Hybrid";
            }

            if (combined.Contains("hev") || combined.Contains("hybrid")
                || (primary.Contains("Electric", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(secondary))
                || secondary.Contains("Electric", StringComparison.OrdinalIgnoreCase))
            {
                return "Hybrid";
            }

            if (combined.Contains("bev") || primary.Contains("Electric", StringComparison.OrdinalIgnoreCase))
            {
                return "Electric";
            }

            if (combined.Contains("flexible") || combined.Contains("ethanol") || combined.Contains("e85"))
            {
                return "Flex Fuel";
            }

            if (primary.Contains("Diesel", StringComparison.OrdinalIgnoreCase))
            {
                return "Diesel";
            }

            if (primary.Contains("Gasoline", StringComparison.OrdinalIgnoreCase))
            {
                return "Gasoline";
            }

            return "Other";
        }
    }
}

