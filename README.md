<p align="center">
  <img src="Track%20Vechicle%20History/Assets/AppIcon.png" alt="Vehicle History Tracker Icon" width="96" />
</p>

# Vehicle History Tracker

A native Windows 11 **WinUI 3** desktop application for managing a multi-vehicle garage, logging maintenance history, attaching receipts and documents, tracking upcoming service intervals, and generating printable PDF maintenance reports.

---

## Download

Self-contained Windows installers (no separate .NET or Windows App SDK runtime required, includes the GNU GPL v3.0 license agreement during setup):

| Architecture | Installer (v1.0.0) | Size | SHA-256 |
| --- | --- | --- | --- |
| **Windows x64 (`x86_64`)** — Intel / AMD 64-bit | [Download VehicleHistoryTracker-Setup-1.0.0-x64.exe](https://github.com/frostygresh/track_vehicle_history/releases/download/v1.0.0/VehicleHistoryTracker-Setup-1.0.0-x64.exe) | 71.0 MB | `0F4F552429E37B08F1157204A140AAED94CE7433ACD47F22C83E4AE416FB5053` |
| **Windows ARM64** — Snapdragon / ARM64 PCs | [Download VehicleHistoryTracker-Setup-1.0.0-arm64.exe](https://github.com/frostygresh/track_vehicle_history/releases/download/v1.0.0/VehicleHistoryTracker-Setup-1.0.0-arm64.exe) | 65.4 MB | `EF69C77B955FA38EC9E60420B14D74B3D0E12E7C7D9C93837F026089CFB02B05` |

All release notes and assets are also available on the [GitHub Releases page](https://github.com/frostygresh/track_vehicle_history/releases/tag/v1.0.0).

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
| Framework | .NET 8 (`net8.0-windows10.0.19041.0`) |
| UI Framework | WinUI 3 / Microsoft Windows App SDK `2.4.0` |
| PDF Generation | QuestPDF `2024.7.1` (Community License) |
| Persistence | `System.Text.Json` with compile-time source generation (`AppJsonContext`) & atomic writes |
| Packaging | Supports both **MSIX Packaged** and **Unpackaged** desktop execution (`x64`, `x86`, `ARM64`) |

---

## Getting Started

### Prerequisites

- **Windows 10** (version 1809 / build `17763` or later) or **Windows 11**
- **.NET 8 SDK** (or newer .NET SDK with .NET 8 targeting pack)
- **Visual Studio 2022 / 2026** with the **.NET desktop development** and **Windows application development** workloads (recommended for debugging MSIX packages)

### Build & Run from Visual Studio

1. Open `Track Vechicle History.slnx`.
2. Select a target platform (`x64`, `x86`, or `ARM64`).
3. Choose either launch profile:
   - **Track Vechicle History (Package)** — runs as a packaged MSIX app.
   - **Track Vechicle History (Unpackaged)** — runs directly as an unpackaged desktop executable.
4. Press **F5** to build and launch.

### Build from Command Line

```powershell
# Debug build (x64)
dotnet build "Track Vechicle History\Track Vechicle History.csproj" -c Debug -p:Platform=x64

# Release build with ReadyToRun and IL trimming (x64)
dotnet build "Track Vechicle History\Track Vechicle History.csproj" -c Release -p:Platform=x64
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
Track Vechicle History.slnx
└── Track Vechicle History/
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

All data stays strictly local on your machine. The storage directory is chosen automatically based on launch mode (accessible directly from **Settings → Open Data Folder**):

- **Packaged (MSIX)**: `%LocalAppData%\Packages\<PackageFamilyName>\LocalState\`
- **Unpackaged**: `%LocalAppData%\TrackVehicleHistory\`

Inside the data folder:

| Path | Contents |
| --- | --- |
| `vehicle-history.json` | All vehicles, maintenance records, reminders, and attachment references |
| `app-settings.json` | User theme, distance unit, and PDF auto-open preferences |
| `Attachments/` | Managed copies of documents and photos attached to maintenance records |
| `Reports/` | Default output directory for quick-saved PDF maintenance reports |

---

## License

Copyright (C) 2026 Brian Frost

This project is licensed under the **GNU General Public License v3.0 (GPL-3.0)** — see the [LICENSE](LICENSE) file for the full license text.

This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.


