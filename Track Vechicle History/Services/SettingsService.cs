using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Track_Vechicle_History.Models;

namespace Track_Vechicle_History.Services
{
    /// <summary>
    /// Persists and restores user preferences (<see cref="AppSettings"/>) using atomic JSON file writes.
    /// </summary>
    public class SettingsService
    {
        private readonly string _filePath;

        /// <summary>
        /// Initializes a new instance of <see cref="SettingsService"/>.
        /// </summary>
        /// <param name="filePath">
        /// Optional path override; defaults to <see cref="AppStoragePaths.SettingsFilePath"/>.
        /// </param>
        public SettingsService(string? filePath = null)
        {
            _filePath = string.IsNullOrWhiteSpace(filePath)
                ? AppStoragePaths.SettingsFilePath
                : filePath;
        }

        /// <summary>
        /// Loads saved preferences from disk, returning default settings if the file is absent or unreadable.
        /// </summary>
        /// <returns>The deserialized <see cref="AppSettings"/> or a fresh default instance.</returns>
        public async Task<AppSettings> LoadAsync()
        {
            try
            {
                if (!File.Exists(_filePath))
                {
                    return new AppSettings();
                }

                string json = await File.ReadAllTextAsync(_filePath);
                return JsonSerializer.Deserialize(json, AppJsonContext.Default.AppSettings) ?? new AppSettings();
            }
            catch
            {
                // Corrupt or unreadable preference files fall back safely to defaults without blocking startup.
                return new AppSettings();
            }
        }

        /// <summary>
        /// Atomically writes <paramref name="settings"/> to disk via a temporary file rename
        /// so unexpected crashes never leave a partially written JSON file.
        /// </summary>
        /// <param name="settings">The settings object to persist.</param>
        public async Task SaveAsync(AppSettings settings)
        {
            string? directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string tempPath = $"{_filePath}.{Guid.NewGuid():N}.tmp";
            try
            {
                await using (FileStream stream = File.Create(tempPath))
                {
                    await JsonSerializer.SerializeAsync(stream, settings, AppJsonContext.Default.AppSettings);
                }

                // Atomically replace the target file once serialization finishes cleanly.
                File.Move(tempPath, _filePath, overwrite: true);
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    try { File.Delete(tempPath); } catch { /* Best-effort cleanup of temp file */ }
                }
            }
        }
    }
}
