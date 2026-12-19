using System;
using System.IO;
using Track_Vechicle_History.Models;

namespace Track_Vechicle_History.Services
{
    /// <summary>
    /// Loads the bundled GNU GPL v3.0 license text and determines whether the user has already
    /// accepted the license (either through the Windows Setup installer or the in-app first-run prompt).
    /// </summary>
    public static class LicenseService
    {
        /// <summary>
        /// Filename optionally written into the install directory by the Inno Setup installer
        /// after the user accepts the GPL v3.0 license during setup.
        /// </summary>
        public const string InstallerMarkerFileName = "license-accepted.txt";

        /// <summary>
        /// Short standard GNU GPL v3.0 notice displayed above the full license text.
        /// </summary>
        public const string ShortGplNotice =
            "Vehicle History Tracker — Copyright (C) 2026 Brian Frost\n\n" +
            "This program is free software: you can redistribute it and/or modify it under the terms of the " +
            "GNU General Public License as published by the Free Software Foundation, either version 3 of the " +
            "License, or (at your option) any later version.\n\n" +
            "This program is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without " +
            "even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU " +
            "General Public License below for more details.";

        /// <summary>
        /// Returns <c>true</c> if the user has already accepted the GPL v3.0 license in <paramref name="settings"/>
        /// or accepted it during installation via the Windows Setup installer.
        /// </summary>
        /// <param name="settings">The active persisted application settings.</param>
        /// <returns><c>true</c> if license acceptance is already recorded; otherwise <c>false</c>.</returns>
        public static bool IsLicenseAccepted(AppSettings settings)
        {
            if (settings.HasAcceptedLicense)
            {
                return true;
            }

            // Avoid prompting a second time when installed via Setup.exe where GPL v3.0 was already accepted.
            string installerMarker = Path.Combine(AppContext.BaseDirectory, InstallerMarkerFileName);
            return File.Exists(installerMarker);
        }

        /// <summary>
        /// Reads the verbatim GNU GPL v3.0 license text bundled at <c>Assets\LICENSE.txt</c>.
        /// </summary>
        /// <returns>The full license document text, or <see cref="ShortGplNotice"/> if the asset is unavailable.</returns>
        public static string LoadFullLicenseText()
        {
            string bundledPath = Path.Combine(AppContext.BaseDirectory, "Assets", "LICENSE.txt");
            if (File.Exists(bundledPath))
            {
                try
                {
                    return File.ReadAllText(bundledPath);
                }
                catch
                {
                    // Fall back to the embedded notice below if reading fails.
                }
            }

            return ShortGplNotice + "\n\nFull license text: https://www.gnu.org/licenses/gpl-3.0.txt";
        }
    }
}

