using System;
using System.IO;
using Windows.Storage;

namespace Track_Vechicle_History.Services
{
    /// <summary>
    /// Resolves local filesystem directories and data file paths safely for both Packaged (MSIX)
    /// and Unpackaged desktop execution modes.
    /// </summary>
    public static class AppStoragePaths
    {
        private static string? _dataDirectory;

        /// <summary>
        /// Gets the root data directory for the application, creating it if it does not yet exist.
        /// Prefers the MSIX <see cref="ApplicationData.LocalFolder"/> when packaged, and falls back
        /// to <c>%LocalAppData%\TrackVehicleHistory</c> when launched unpackaged.
        /// </summary>
        public static string DataDirectory
        {
            get
            {
                if (!string.IsNullOrEmpty(_dataDirectory))
                {
                    return _dataDirectory;
                }

                try
                {
                    // Succeeds when running with MSIX package identity.
                    _dataDirectory = ApplicationData.Current.LocalFolder.Path;
                }
                catch
                {
                    // Fallback for unpackaged desktop launches where ApplicationData.Current throws InvalidOperationException.
                    string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                    _dataDirectory = Path.Combine(localAppData, "TrackVehicleHistory");
                }

                Directory.CreateDirectory(_dataDirectory);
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
    }
}
