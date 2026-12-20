<p align="center">
  <img src="Track%20Vehicle%20History/Assets/AppIcon.png" alt="Vehicle History Tracker Icon" width="96" />
</p>

# Vehicle History Tracker

A native Windows 11 **WinUI 3** desktop application for managing a multi-vehicle garage, logging maintenance history, attaching receipts and documents, tracking upcoming service intervals, and generating printable PDF maintenance reports.

---

## Download

Self-contained Windows installers (no separate .NET or Windows App SDK runtime required, includes the GNU GPL v3.0 license agreement during setup):

| Architecture | Installer (v1.0.7) | Size | SHA-256 |
| --- | --- | --- | --- |
| **Windows x64 (`x86_64`)** — Intel / AMD 64-bit | [Download VehicleHistoryTracker-Setup-1.0.7-x64.exe](https://github.com/frostygresh/track_vehicle_history/releases/download/v1.0.7/VehicleHistoryTracker-Setup-1.0.7-x64.exe) | 72.5 MB | `8474A755CD7FAA447D3D6A00DD072828C4817D19B25C9F9F4FACF1F231233B88` |
| **Windows ARM64** — Snapdragon / ARM64 PCs | [Download VehicleHistoryTracker-Setup-1.0.7-arm64.exe](https://github.com/frostygresh/track_vehicle_history/releases/download/v1.0.7/VehicleHistoryTracker-Setup-1.0.7-arm64.exe) | 66.4 MB | `9A5477267E28780E7486E888A45A4E4CBD6E9BC28AA9FF154C4EE7DDD36F5BDA` |

All release notes and previous versions are available on the [GitHub Releases page](https://github.com/frostygresh/track_vehicle_history/releases).

---

## Features

- **Garage Dashboard**
  - Fleet-wide KPI cards tracking total vehicles, total & year-to-date maintenance spend, active service alerts, and most recent activity.
  - Color-coded vehicle cards with odometer, spend, record counts, urgent alert pills, and quick actions (**Open History**, **Log Service**, **Edit**).
  - First-run onboarding view with an optional **Load Sample Garage** action to explore the app immediately.
- **Multi-Vehicle Management**
  - Store rich vehicle profiles: Name, Year, Make, Model/Trim, VIN, License Plate, Exterior Color, Engine/Drivetrain, Fuel Type, Current Odometer, Purchase Date & Price, Tag Color, and Notes.
  - Automatic odometer synchronization whenever a higher-mileage maintenance record is logged.
- **Maintenance Log**
  - Log, edit, duplicate, and delete service records with confirmation prompts.
  - Built-in **12 Quick Service Presets** (Oil & Filter Change, Tire Rotation, Brake Pads, Air/Cabin Filters, Battery, Transmission, Coolant Flush, Alignment, Inspection, Wipers, Spark Plugs) with suggested intervals.
  - Track category, service date, odometer, cost, shop/provider (with autocomplete from past entries + `DIY / Self`), parts/fluids used, and detailed notes.
  - Live search across work performed, parts, shops, notes, categories, and attached filenames, paired with category filtering and multi-mode sorting.
- **Document & Receipt Attachments**
  - Attach invoices, receipts, inspection sheets, photos, or any file type via the multi-file picker or **drag-and-drop** inside the maintenance dialog—or via the quick-attach button on any record card.
  - Files are copied into a managed local `Attachments/` folder with collision-safe names so records stay intact even if originals are moved or deleted.
  - Click any attachment chip to open it in the default Windows viewer, or right-click to **Open Document**, **Save Copy As...**, **Show in File Explorer**, or **Remove Attachment**.
- **Upcoming & Overdue Reminders**
  - Set optional **Next Due Date** and/or **Next Due Odometer** targets with one-click interval helpers (`+5,000 mi` / `+8,000 km`, `+10,000 mi` / `+15,000 km`, `+6 Months`, `+1 Year`).
  - Automatically categorizes active items into **Overdue**, **Due Soon** (within 30 days or 1,000 mi / 1,600 km), and **Scheduled**, surfaced via a live badge in the navigation rail.
  - One-click **Log Completed** pre-fills the new service entry and dismisses the prior reminder upon saving.
- **PDF Report Studio & Data Portability**
  - Generate branded **Single Vehicle** dossiers or **Full Fleet Summary** PDF reports powered by **QuestPDF**, complete with vehicle profile cards, KPI strips, category spend breakdown bars, upcoming reminders, itemized history tables, attachment listings, date-range filters, and `Page X of Y` footers.
  - Export individual vehicles or the entire garage to UTF-8 **CSV** spreadsheets (Excel / Google Sheets ready).
  - Create and restore **JSON** backups with **Merge** or **Replace** modes, including automatic migration and category inference for legacy history files.
- **Fluent Design & Personalization**
  - Windows 11 **Mica** backdrop, custom title bar with adaptive caption colors, and live **System / Light / Dark** theme switching.
  - Switch seamlessly between **Miles (`mi`)** and **Kilometers (`km`)** across all views, reminders, exports, and reports.

---

## Tech Stack

| Component | Technology |
| --- | --- |
| Framework | .NET 10 (`net10.0-windows10.0.19041.0`) |
| UI Framework | WinUI 3 / Microsoft Windows App SDK `2.4.0` |
| PDF Generation | QuestPDF `2024.7.1` (Community License) |
| Persistence | `System.Text.Json` with compile-time source generation (`AppJsonContext`) & atomic writes |
| Packaging | Supports both **MSIX Packaged** and **Unpackaged** desktop execution (`x64`, `x86`, `ARM64`) |

---

## Getting Started

### Prerequisites

- **Windows 10** (version 1809 / build `17763` or later) or **Windows 11**
- **.NET 10 SDK** (or newer .NET SDK with .NET 10 targeting pack)
- **Visual Studio 2022 / 2026** with the **.NET desktop development** and **Windows application development** workloads (recommended for debugging MSIX packages)

### Build & Run from Visual Studio

1. Open `Track Vehicle History.slnx`.
2. Select a target platform (`x64`, `x86`, or `ARM64`).
3. Choose either launch profile:
   - **Track Vehicle History (Package)** — runs as a packaged MSIX app.
   - **Track Vehicle History (Unpackaged)** — runs directly as an unpackaged desktop executable.
4. Press **F5** to build and launch.

### Build from Command Line

```powershell
# Debug build (x64)
dotnet build "Track Vehicle History\Track Vehicle History.csproj" -c Debug -p:Platform=x64

# Release build with ReadyToRun and IL trimming (x64)
dotnet build "Track Vehicle History\Track Vehicle History.csproj" -c Release -p:Platform=x64
```

### Build Windows Setup Installer (with GPL v3.0 Acceptance)

Because Windows MSIX App Installer does not provide a license acceptance step natively, this repository includes both:

1. **Inno Setup Windows Installer** (`Installer/VehicleHistoryTracker.iss`) — presents the full GNU GPL v3.0 license and requires selecting **"I accept the agreement"** before installation proceeds:
   ```powershell
   # Requires Inno Setup 6 (winget install JRSoftware.InnoSetup)
   .\Installer\build-installer.ps1 -Platform x64 -Version 1.0.0
   ```
2. **In-App First-Run License Gate** — when installed via MSIX or launched unpackaged without the Setup installer, the app prompts the user to read and accept the GNU GPL v3.0 notice before continuing (also viewable anytime under **Settings → View GNU GPL v3.0 License**).

---

## Project Structure

```text
Track Vehicle History.slnx
└── Track Vehicle History/
    ├── App.xaml / App.xaml.cs                  # Application entry point, shared styles & GarageStore singleton
    ├── MainWindow.xaml / MainWindow.xaml.cs    # Mica title bar, NavigationView shell, theme & toast InfoBar
    ├── Assets/                                 # Custom vehicle app icon (.ico, 512px PNG & MSIX tile assets)
    ├── Controls/
    │   ├── VehicleDialog.xaml(.cs)             # Add / Edit vehicle profile modal dialog
    │   └── MaintenanceRecordDialog.xaml(.cs)   # Add / Edit service modal with presets, reminders & attachments
    ├── Converters/
    │   └── ValueConverters.cs                  # Hex color brush helpers & XAML value converters
    ├── Models/
    │   ├── AppSettings.cs                      # Theme, distance unit & PDF viewer preferences
    │   ├── MaintenanceAttachment.cs            # Attached document metadata & file-type visuals
    │   ├── MaintenanceCategory.cs              # Categories, fuel types, vehicle colors & quick service presets
    │   ├── MaintenanceReminderItem.cs          # Evaluated reminder urgency projection
    │   ├── ReportOptions.cs                    # PDF report section & date-range configuration
    │   ├── Vehicle.cs                          # Vehicle entity & computed summary properties
    │   └── VehicleMaintenanceRecord.cs         # Maintenance record entity & display properties
    ├── Services/
    │   ├── AppJsonContext.cs                   # Trim-safe System.Text.Json source generation context
    │   ├── AppStoragePaths.cs                  # Packaged (MSIX) & Unpackaged local folder path resolver
    │   ├── AttachmentStorageService.cs         # Managed attachment import, open, copy, reveal & cleanup
    │   ├── CsvExportService.cs                 # RFC-4180 UTF-8 CSV spreadsheet exporter
    │   ├── SampleDataProvider.cs               # Built-in sample fleet generator
    │   ├── SettingsService.cs                  # Atomic settings persistence
    │   ├── VehicleHistoryStore.cs              # Atomic history persistence & legacy format migration
    │   └── VehicleReportGenerator.cs           # QuestPDF single-vehicle & fleet report builder
    ├── State/
    │   └── GarageStore.cs                      # Reactive app state, CRUD with rollback & reminder evaluation
    └── Views/
        ├── DashboardPage.xaml(.cs)             # Fleet KPIs, vehicle cards, alerts & recent activity
        ├── MaintenanceLogPage.xaml(.cs)        # Vehicle workspace, search/filter/sort & attachment chips
        ├── RemindersPage.xaml(.cs)             # Overdue, Due Soon & Scheduled interval tracker
        ├── ReportsPage.xaml(.cs)               # PDF Report Studio, CSV export & JSON backup/restore
        └── SettingsPage.xaml(.cs)              # Theme, distance units, storage stats & data tools
```

---

## Local Data Storage

All data stays strictly local on your machine in `%LocalAppData%\TrackVehicleHistory\` (accessible directly from **Settings → Open Data Folder**) and is shared across both **Packaged (MSIX)** and **Unpackaged** launches so upgrades and reinstalls always preserve your garage.

Inside the data folder:

| Path | Contents |
| --- | --- |
| `vehicle-history.json` | All vehicles, maintenance records, reminders, and attachment references |
| `app-settings.json` | User theme, distance unit, and PDF auto-open preferences |
| `Attachments/` | Managed copies of documents and photos attached to maintenance records |
| `Reports/` | Default output directory for quick-saved PDF maintenance reports |

---

## Changelog

### [v1.0.7](https://github.com/frostygresh/track_vehicle_history/releases/tag/v1.0.7) — 2026-12-19
- **Upgraded to .NET 10 (LTS)**: Migrated from `net8.0-windows10.0.19041.0` to `net10.0-windows10.0.19041.0` and updated the self-contained Windows installer pipeline to bundle the .NET 10 runtime.

### [v1.0.6](https://github.com/frostygresh/track_vehicle_history/releases/tag/v1.0.6) — 2026-12-19
- **Online VIN Decoder (NHTSA vPIC)**: Added a **Decode** button next to the **VIN** field in the Add / Edit Vehicle dialog to automatically populate Year, Make, Model / Trim, Engine / Drivetrain, Fuel Type, and (when blank) Vehicle Name.
- **VIN Validation & Inline Feedback**: Validates 17-character VINs, shows an inline loading spinner and status/check-digit alerts, and cancels in-flight lookups cleanly if the dialog closes.

### [v1.0.5](https://github.com/frostygresh/track_vehicle_history/releases/tag/v1.0.5) — 2026-12-19
- **Unified Local Data Storage**: Both **Packaged (MSIX)** and **Unpackaged (Inno Setup)** launches now share `%LocalAppData%\TrackVehicleHistory\` directly so vehicle history, settings, and attachments are always preserved across upgrades, reinstalls, and Visual Studio runs.
- **Automatic Legacy Migration**: Packaged MSIX builds automatically migrate any existing data from `ApplicationData.Current.LocalFolder` into `%LocalAppData%\TrackVehicleHistory\` on first run.

### [v1.0.4](https://github.com/frostygresh/track_vehicle_history/releases/tag/v1.0.4) — 2026-12-19
- **Published Version in Settings**: Added a live version badge in the **Settings** header and inside the **About** section for both MSIX-packaged and unpackaged builds.
- **Explicit About Section**: Added an **About** heading to the Settings About card alongside the version badge and license link.
- **MSIX Manifest & Build Versioning**: Cleaned up `Package.appxmanifest` metadata, tile assets, and capabilities, and updated `build-installer.ps1` to embed the release version into published binaries.

### [v1.0.3](https://github.com/frostygresh/track_vehicle_history/releases/tag/v1.0.3) — 2026-12-19
- **Fixed Vehicle Year Input in Add/Edit Vehicle Dialog**: Replaced the `Year` `NumberBox` with a 4-digit numeric `TextBox` so the model year can always be typed, edited, and cleared cleanly without WinUI `NumberBox` focus or `NaN` issues.
- **Reliable Numeric Field Submission**: Improved numeric parsing for Odometer and Purchase Price in the vehicle dialog so values typed immediately before submitting are always preserved.

### [v1.0.2](https://github.com/frostygresh/track_vehicle_history/releases/tag/v1.0.2) — 2026-12-19
- **Corrected Project & Executable Naming**: Renamed solution, project, namespaces, manifests, and executable from `Track Vechicle History` to **`Track Vehicle History`** (`Track Vehicle History.exe`).
- **Seamless Upgrade Cleanup**: Installer automatically removes legacy `Track Vechicle History.*` binaries when upgrading over `v1.0.0` or `v1.0.1`.
- **Full Scaled MSIX Visual Assets**: Bundled complete multi-DPI scaled tile and logo assets.

### [v1.0.1](https://github.com/frostygresh/track_vehicle_history/releases/tag/v1.0.1) — 2026-12-19
- **Clickable URLs in Notes & Observations**: Embedded `https://`, `http://`, and `www.` links inside maintenance notes and vehicle notes now render as clickable inline hyperlinks that launch your default browser.
- **Edit Dialog Link Chips**: Detected URLs in **Notes & Observations** appear as clickable launch chips directly below the notes editor.
- **Clickable PDF Report Hyperlinks**: Embedded note URLs now export as clickable blue underlined hyperlinks inside generated QuestPDF reports.

### [v1.0.0](https://github.com/frostygresh/track_vehicle_history/releases/tag/v1.0.0) — 2026-12-19
- **Initial Release**: Complete WinUI 3 Fluent Design rewrite with Mica title bar, Garage Dashboard, Maintenance Log (search, filter, sort, 12 quick presets), Upcoming & Overdue Service Reminders, PDF Report Studio (Single-Vehicle & Full-Fleet QuestPDF reports), UTF-8 CSV export, and JSON backup/restore.
- **Document & Receipt Attachments**: Multi-file picker and drag-and-drop document attachment support with managed local storage, click-to-open, save-copy-as, reveal in File Explorer, and automatic cleanup.
- **Custom Icon & Installers**: Custom Windows 11 Fluent vehicle app icon, self-contained `x64` and `ARM64` Inno Setup Windows installers with mandatory GNU GPL v3.0 license acceptance, and in-app first-run GPL v3.0 license dialog for MSIX/unpackaged launches.

---

## License

Copyright (C) 2026 Brian Frost

This project is licensed under the **GNU General Public License v3.0 (GPL-3.0)** — see the [LICENSE](LICENSE) file for the full license text.

This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.


