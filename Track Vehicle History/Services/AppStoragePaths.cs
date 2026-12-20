using System;
using System.IO;
using Windows.Storage;

namespace Track_Vehicle_History.Services
{
    /// <summary>
    /// Resolves local filesystem directories and data file paths consistently across both Packaged (MSIX)
    /// and Unpackaged desktop execution modes so vehicle history, settings, and attachments are always shared
    /// and preserved across installs, upgrades, and Visual Studio debugging runs.
    /// </summary>
    public static class AppStoragePaths
    {
        private static string? _dataDirectory;

        /// <summary>
        /// Gets the shared root data directory (<c>%LocalAppData%\TrackVehicleHistory</c>), creating it if needed
        /// and migrating any existing files from a legacy MSIX <see cref="ApplicationData.LocalFolder"/> on first run.
        /// </summary>
        public static string DataDirectory
        {
            get
            {
                if (!string.IsNullOrEmpty(_dataDirectory))
                {
                    return _dataDirectory;
                }

                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string sharedDir = Path.Combine(localAppData, "TrackVehicleHistory");
                Directory.CreateDirectory(sharedDir);

                TryMigrateLegacyPackagedData(sharedDir);

                _dataDirectory = sharedDir;
                return _dataDirectory;
            }
        }

        /// <summary>Gets the full path to the primary vehicle maintenance history JSON file.</summary>
        public static string HistoryFilePath => Path.Combine(DataDirectory, "vehicle-history.json");

        /// <summary>Gets the full path to the persisted user preferences JSON file.</summary>
        public static string SettingsFilePath => Path.Combine(DataDirectory, "app-settings.json");

        /// <summary>Gets (and ensures the existence of) the default directory for quick-saved PDF reports.</summary>
        public static string ReportsDirectory
        {
            get
            {
                string path = Path.Combine(DataDirectory, "Reports");
                Directory.CreateDirectory(path);
                return path;
            }
        }

        /// <summary>Gets (and ensures the existence of) the managed directory storing attached maintenance documents.</summary>
        public static string AttachmentsDirectory
        {
            get
            {
                string path = Path.Combine(DataDirectory, "Attachments");
                Directory.CreateDirectory(path);
                return path;
            }
        }

        /// <summary>
        /// When launched as a packaged MSIX app, copies any previously saved history, settings, attachments, or reports
        /// from <see cref="ApplicationData.LocalFolder"/> into <paramref name="sharedDir"/> without overwriting newer files.
        /// </summary>
        private static void TryMigrateLegacyPackagedData(string sharedDir)
        {
            string? legacyDir;
            try
            {
                legacyDir = ApplicationData.Current.LocalFolder.Path;
            }
            catch
            {
                // Unpackaged launch: no MSIX LocalFolder to migrate.
                return;
            }

            if (string.IsNullOrWhiteSpace(legacyDir)
                || string.Equals(legacyDir, sharedDir, StringComparison.OrdinalIgnoreCase)
                || !Directory.Exists(legacyDir))
            {
                return;
            }

            try
            {
                CopyFileIfMissing(Path.Combine(legacyDir, "vehicle-history.json"), Path.Combine(sharedDir, "vehicle-history.json"));
                CopyFileIfMissing(Path.Combine(legacyDir, "app-settings.json"), Path.Combine(sharedDir, "app-settings.json"));
                CopyDirectoryContentsIfMissing(Path.Combine(legacyDir, "Attachments"), Path.Combine(sharedDir, "Attachments"));
                CopyDirectoryContentsIfMissing(Path.Combine(legacyDir, "Reports"), Path.Combine(sharedDir, "Reports"));
            }
            catch
            {
                // Best-effort migration; never block startup on legacy folder copy errors.
            }
        }

        private static void CopyFileIfMissing(string sourcePath, string destPath)
        {
            if (File.Exists(sourcePath) && !File.Exists(destPath))
            {
                File.Copy(sourcePath, destPath, overwrite: false);
            }
        }

        private static void CopyDirectoryContentsIfMissing(string sourceDir, string destDir)
        {
            if (!Directory.Exists(sourceDir))
            {
                return;
            }

            Directory.CreateDirectory(destDir);
            foreach (string sourceFile in Directory.EnumerateFiles(sourceDir))
            {
                string destFile = Path.Combine(destDir, Path.GetFileName(sourceFile));
                if (!File.Exists(destFile))
                {
                    File.Copy(sourceFile, destFile, overwrite: false);
                }
            }
        }
    }
}
