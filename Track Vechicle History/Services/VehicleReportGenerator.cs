using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Track_Vechicle_History.Models;

namespace Track_Vechicle_History.Services
{
    /// <summary>
    /// Generates printable PDF maintenance dossiers for a single vehicle or the entire fleet using QuestPDF.
    /// Supports configurable sections, date range filtering, category spend visualizations, and paginated footers.
    /// </summary>
    public class VehicleReportGenerator
    {
        private const string SlateDark = "#0F172A";
        private const string SlateMedium = "#334155";
        private const string SlateMuted = "#64748B";
        private const string SurfaceLight = "#F8FAFC";
        private const string BorderLight = "#E2E8F0";

        /// <summary>
        /// Configures the QuestPDF Community license once before any document is constructed.
        /// </summary>
        static VehicleReportGenerator()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        /// <summary>
        /// Builds a filesystem-safe, timestamped default PDF filename from a vehicle or report title.
        /// </summary>
        /// <param name="baseTitle">Human-readable base name such as <see cref="Vehicle.DisplayName"/>.</param>
        /// <returns>A sanitized filename ending in <c>.pdf</c>.</returns>
        public static string BuildDefaultFileName(string baseTitle)
        {
            string safeName = string.Join("_", baseTitle.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries)).Trim();
            if (string.IsNullOrWhiteSpace(safeName))
            {
                safeName = "vehicle-report";
            }

            return $"{safeName}-{DateTime.Now:yyyyMMdd-HHmm}.pdf";
        }

        /// <summary>
        /// Generates a single-vehicle PDF report inside <paramref name="outputDirectory"/> with an automatic timestamped filename.
        /// </summary>
        /// <param name="vehicle">The vehicle whose maintenance history will be rendered.</param>
        /// <param name="outputDirectory">Directory where the PDF should be created.</param>
        /// <param name="options">Optional report customization flags; defaults to all sections enabled.</param>
        /// <returns>The full path to the generated PDF file.</returns>
        public string GenerateVehicleReport(Vehicle vehicle, string outputDirectory, ReportOptions? options = null)
        {
            Directory.CreateDirectory(outputDirectory);
            string filePath = Path.Combine(outputDirectory, BuildDefaultFileName(vehicle.DisplayName));
            GenerateVehicleReportToFile(vehicle, filePath, options ?? new ReportOptions());
            return filePath;
        }

        /// <summary>
        /// Generates a detailed single-vehicle PDF maintenance report directly to <paramref name="filePath"/>.
        /// </summary>
        /// <param name="vehicle">The target vehicle.</param>
        /// <param name="filePath">Exact output path for the PDF document.</param>
        /// <param name="options">Section toggles, date bounds, and distance unit preferences.</param>
        public void GenerateVehicleReportToFile(Vehicle vehicle, string filePath, ReportOptions options)
        {
            EnsureParentDirectory(filePath);
            List<VehicleMaintenanceRecord> records = FilterRecords(vehicle.MaintenanceRecords, options);
            string accentHex = vehicle.AccentHex;
            string unit = options.DistanceUnitShort;

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(32);
                    page.Size(PageSizes.Letter);
                    page.DefaultTextStyle(x => x.FontSize(9.5f).FontColor(SlateDark));

                    // Branded dark banner header with vehicle accent stripe.
                    page.Header().Column(header =>
                    {
                        header.Item().Background(SlateDark).Padding(16).Row(row =>
                        {
                            row.RelativeItem().Column(col =>
                            {
                                col.Item().Text("VEHICLE MAINTENANCE REPORT")
                                    .FontSize(8.5f)
                                    .SemiBold()
                                    .LetterSpacing(0.08f)
                                    .FontColor("#94A3B8");
                                col.Item().PaddingTop(3).Text(vehicle.DisplayName)
                                    .FontSize(17)
                                    .Bold()
                                    .FontColor(Colors.White);

                                string rangeText = BuildDateRangeLabel(options);
                                col.Item().PaddingTop(2).Text(rangeText)
                                    .FontSize(9)
                                    .FontColor("#CBD5E1");
                            });

                            row.ConstantItem(130).AlignRight().AlignMiddle().Column(col =>
                            {
                                col.Item().AlignRight().Text("Generated").FontSize(8).FontColor("#94A3B8");
                                col.Item().AlignRight().Text(DateTime.Now.ToString("MMM d, yyyy")).SemiBold().FontSize(10).FontColor(Colors.White);
                                col.Item().AlignRight().Text(DateTime.Now.ToString("h:mm tt")).FontSize(8.5f).FontColor("#CBD5E1");
                            });
                        });

                        header.Item().Height(3).Background(accentHex);
                    });

                    // Main report body composed dynamically based on enabled ReportOptions flags.
                    page.Content().PaddingTop(14).Column(content =>
                    {
                        content.Spacing(14);

                        if (options.IncludeVehicleSpecs)
                        {
                            ComposeVehicleSpecsCard(content, vehicle, unit);
                        }

                        if (options.IncludeCostSummary)
                        {
                            ComposeKpiStrip(content, vehicle, records, unit);
                        }

                        if (options.IncludeCategoryBreakdown && records.Any(r => r.Cost.HasValue && r.Cost.Value > 0))
                        {
                            ComposeCategoryBreakdown(content, records, accentHex);
                        }

                        if (options.IncludeUpcomingReminders)
                        {
                            var activeReminders = vehicle.MaintenanceRecords
                                .Where(r => r.HasReminder)
                                .OrderBy(r => r.NextDueDate ?? DateTimeOffset.MaxValue)
                                .ToList();

                            if (activeReminders.Count > 0)
                            {
                                ComposeUpcomingSection(content, activeReminders, vehicle.LatestMileage, unit);
                            }
                        }

                        ComposeMaintenanceTable(content, records, options, unit);
                    });

                    // Repeating footer with dynamic page numbering.
                    page.Footer().PaddingTop(8).BorderTop(1).BorderColor(BorderLight).PaddingTop(6).Row(row =>
                    {
                        row.RelativeItem().Text("Vehicle History Tracker — Maintenance & Service Documentation")
                            .FontSize(8)
                            .FontColor(SlateMuted);
                        row.ConstantItem(100).AlignRight().Text(text =>
                        {
                            text.DefaultTextStyle(x => x.FontSize(8).FontColor(SlateMuted));
                            text.Span("Page ");
                            text.CurrentPageNumber();
                            text.Span(" of ");
                            text.TotalPages();
                        });
                    });
                });
            }).GeneratePdf(filePath);
        }

        /// <summary>
        /// Generates a multi-vehicle fleet summary PDF containing garage-wide KPIs, a vehicle inventory table,
        /// and per-vehicle maintenance logs.
        /// </summary>
        /// <param name="vehicles">All vehicles to include in the fleet dossier.</param>
        /// <param name="filePath">Exact output path for the PDF file.</param>
        /// <param name="options">Date bounds, notes toggle, and distance unit preferences.</param>
        public void GenerateFleetReportToFile(IReadOnlyList<Vehicle> vehicles, string filePath, ReportOptions options)
        {
            EnsureParentDirectory(filePath);
            string unit = options.DistanceUnitShort;
            var allRecords = vehicles
                .SelectMany(v => FilterRecords(v.MaintenanceRecords, options).Select(r => (Vehicle: v, Record: r)))
                .OrderByDescending(x => x.Record.ServiceDate)
                .ToList();

            decimal totalFleetSpend = allRecords.Sum(x => x.Record.Cost ?? 0m);

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(32);
                    page.Size(PageSizes.Letter);
                    page.DefaultTextStyle(x => x.FontSize(9.5f).FontColor(SlateDark));

                    page.Header().Column(header =>
                    {
                        header.Item().Background(SlateDark).Padding(16).Row(row =>
                        {
                            row.RelativeItem().Column(col =>
                            {
                                col.Item().Text("FLEET MAINTENANCE SUMMARY")
                                    .FontSize(8.5f)
                                    .SemiBold()
                                    .LetterSpacing(0.08f)
                                    .FontColor("#94A3B8");
                                col.Item().PaddingTop(3).Text($"Garage Overview ({vehicles.Count} {(vehicles.Count == 1 ? "Vehicle" : "Vehicles")})")
                                    .FontSize(17)
                                    .Bold()
                                    .FontColor(Colors.White);
                                col.Item().PaddingTop(2).Text(BuildDateRangeLabel(options))
                                    .FontSize(9)
                                    .FontColor("#CBD5E1");
                            });

                            row.ConstantItem(130).AlignRight().AlignMiddle().Column(col =>
                            {
                                col.Item().AlignRight().Text("Generated").FontSize(8).FontColor("#94A3B8");
                                col.Item().AlignRight().Text(DateTime.Now.ToString("MMM d, yyyy")).SemiBold().FontSize(10).FontColor(Colors.White);
                            });
                        });

                        header.Item().Height(3).Background("#2563EB");
                    });

                    page.Content().PaddingTop(14).Column(content =>
                    {
                        content.Spacing(14);

                        // Top-level fleet KPIs
                        content.Item().Row(row =>
                        {
                            row.Spacing(10);
                            ComposeKpiBox(row.RelativeItem(), "Vehicles", vehicles.Count.ToString("N0"));
                            ComposeKpiBox(row.RelativeItem(), "Service Records", allRecords.Count.ToString("N0"));
                            ComposeKpiBox(row.RelativeItem(), "Total Maintenance Spend", totalFleetSpend.ToString("C2"));
                            decimal avgPerVehicle = vehicles.Count > 0 ? totalFleetSpend / vehicles.Count : 0m;
                            ComposeKpiBox(row.RelativeItem(), "Avg Spend / Vehicle", avgPerVehicle.ToString("C2"));
                        });

                        // Summary inventory table comparing all vehicles side by side
                        content.Item().Column(section =>
                        {
                            section.Item().PaddingBottom(6).Text("Fleet Inventory").Bold().FontSize(12).FontColor(SlateDark);
                            section.Item().Table(table =>
                            {
                                table.ColumnsDefinition(cols =>
                                {
                                    cols.RelativeColumn(2.4f);
                                    cols.RelativeColumn(1.4f);
                                    cols.RelativeColumn(1.1f);
                                    cols.RelativeColumn(0.9f);
                                    cols.RelativeColumn(1.1f);
                                });

                                table.Header(header =>
                                {
                                    HeaderCell(header.Cell(), "Vehicle");
                                    HeaderCell(header.Cell(), "Plate / VIN");
                                    HeaderCell(header.Cell(), "Odometer", right: true);
                                    HeaderCell(header.Cell(), "Records", right: true);
                                    HeaderCell(header.Cell(), "Total Spend", right: true);
                                });

                                int idx = 0;
                                foreach (Vehicle v in vehicles.OrderBy(v => v.DisplayName))
                                {
                                    List<VehicleMaintenanceRecord> vRecords = FilterRecords(v.MaintenanceRecords, options);
                                    string rowBg = idx % 2 == 1 ? SurfaceLight : Colors.White;
                                    string idInfo = !string.IsNullOrWhiteSpace(v.LicensePlate)
                                        ? v.LicensePlate
                                        : (!string.IsNullOrWhiteSpace(v.Vin) ? v.Vin : "—");

                                    BodyCell(table.Cell(), rowBg).Column(c =>
                                    {
                                        c.Item().Text(v.Name).SemiBold();
                                        if (!string.IsNullOrWhiteSpace(v.YearMakeModel))
                                        {
                                            c.Item().Text(v.YearMakeModel).FontSize(8.5f).FontColor(SlateMuted);
                                        }
                                    });
                                    BodyCell(table.Cell(), rowBg).Text(idInfo).FontSize(8.5f);
                                    BodyCell(table.Cell(), rowBg).AlignRight().Text(v.LatestMileage > 0 ? $"{v.LatestMileage:N0} {unit}" : "—");
                                    BodyCell(table.Cell(), rowBg).AlignRight().Text(vRecords.Count.ToString("N0"));
                                    BodyCell(table.Cell(), rowBg).AlignRight().Text(vRecords.Sum(r => r.Cost ?? 0m).ToString("C2")).SemiBold();
                                    idx++;
                                }
                            });
                        });

                        // Individual vehicle service history tables
                        foreach (Vehicle vehicle in vehicles.OrderBy(v => v.DisplayName))
                        {
                            List<VehicleMaintenanceRecord> vRecords = FilterRecords(vehicle.MaintenanceRecords, options);
                            content.Item().PaddingTop(6).Column(sec =>
                            {
                                sec.Item().PaddingBottom(4).Row(r =>
                                {
                                    r.ConstantItem(4).Background(vehicle.AccentHex);
                                    r.RelativeItem().PaddingLeft(8).Text(vehicle.DisplayName).Bold().FontSize(11.5f);
                                    r.ConstantItem(130).AlignRight().Text($"{vRecords.Count} records • {vRecords.Sum(x => x.Cost ?? 0m):C2}")
                                        .FontSize(8.5f)
                                        .FontColor(SlateMuted);
                                });

                                ComposeMaintenanceTable(sec, vRecords, options, unit, showSectionHeading: false);
                            });
                        }
                    });

                    page.Footer().PaddingTop(8).BorderTop(1).BorderColor(BorderLight).PaddingTop(6).Row(row =>
                    {
                        row.RelativeItem().Text("Vehicle History Tracker — Fleet Summary Report")
                            .FontSize(8)
                            .FontColor(SlateMuted);
                        row.ConstantItem(100).AlignRight().Text(text =>
                        {
                            text.DefaultTextStyle(x => x.FontSize(8).FontColor(SlateMuted));
                            text.Span("Page ");
                            text.CurrentPageNumber();
                            text.Span(" of ");
                            text.TotalPages();
                        });
                    });
                });
            }).GeneratePdf(filePath);
        }

        /// <summary>
        /// Renders a 4-column vehicle profile card displaying populated specs (VIN, plate, engine, color, etc.) and vehicle notes.
        /// </summary>
        private static void ComposeVehicleSpecsCard(ColumnDescriptor content, Vehicle vehicle, string unit)
        {
            var specs = new List<(string Label, string Value)>();
            if (!string.IsNullOrWhiteSpace(vehicle.YearMakeModel)) specs.Add(("Vehicle", vehicle.YearMakeModel));
            if (!string.IsNullOrWhiteSpace(vehicle.Vin)) specs.Add(("VIN", vehicle.Vin));
            if (!string.IsNullOrWhiteSpace(vehicle.LicensePlate)) specs.Add(("License Plate", vehicle.LicensePlate));
            if (!string.IsNullOrWhiteSpace(vehicle.Engine)) specs.Add(("Engine", vehicle.Engine));
            if (!string.IsNullOrWhiteSpace(vehicle.FuelType)) specs.Add(("Fuel Type", vehicle.FuelType));
            if (!string.IsNullOrWhiteSpace(vehicle.Color)) specs.Add(("Color", vehicle.Color));
            if (vehicle.PurchaseDate.HasValue) specs.Add(("Purchase Date", vehicle.PurchaseDate.Value.ToString("MMM d, yyyy")));
            if (vehicle.LatestMileage > 0) specs.Add(("Current Odometer", $"{vehicle.LatestMileage:N0} {unit}"));

            if (specs.Count == 0 && string.IsNullOrWhiteSpace(vehicle.Notes))
            {
                return;
            }

            content.Item().Border(1).BorderColor(BorderLight).Background(SurfaceLight).Padding(12).Column(card =>
            {
                card.Spacing(8);
                card.Item().Text("VEHICLE PROFILE").FontSize(8).Bold().LetterSpacing(0.06f).FontColor(SlateMuted);

                if (specs.Count > 0)
                {
                    card.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.RelativeColumn();
                            cols.RelativeColumn();
                            cols.RelativeColumn();
                            cols.RelativeColumn();
                        });

                        foreach (var (label, value) in specs)
                        {
                            table.Cell().PaddingBottom(6).PaddingRight(8).Column(c =>
                            {
                                c.Item().Text(label).FontSize(7.5f).FontColor(SlateMuted);
                                c.Item().Text(value).FontSize(9.5f).SemiBold().FontColor(SlateDark);
                            });
                        }
                    });
                }

                if (!string.IsNullOrWhiteSpace(vehicle.Notes))
                {
                    card.Item().BorderTop(1).BorderColor(BorderLight).PaddingTop(6).Text(t =>
                    {
                        t.DefaultTextStyle(x => x.FontSize(8.5f).FontColor(SlateMedium));
                        t.Span("Notes: ").SemiBold();
                        AppendLinkifiedText(t, vehicle.Notes);
                    });
                }
            });
        }

        /// <summary>
        /// Renders a 4-box executive summary strip showing service count, latest odometer, total spend, and average cost.
        /// </summary>
        private static void ComposeKpiStrip(ColumnDescriptor content, Vehicle vehicle, List<VehicleMaintenanceRecord> records, string unit)
        {
            decimal totalCost = records.Sum(r => r.Cost ?? 0m);
            int pricedCount = records.Count(r => r.Cost.HasValue);
            decimal avgCost = pricedCount > 0 ? totalCost / pricedCount : 0m;
            int latestOdo = records.Count > 0 ? Math.Max(vehicle.LatestMileage, records.Max(r => r.Mileage)) : vehicle.LatestMileage;

            content.Item().Row(row =>
            {
                row.Spacing(10);
                ComposeKpiBox(row.RelativeItem(), "Total Services", records.Count.ToString("N0"));
                ComposeKpiBox(row.RelativeItem(), "Latest Odometer", latestOdo > 0 ? $"{latestOdo:N0} {unit}" : "—");
                ComposeKpiBox(row.RelativeItem(), "Total Spend", totalCost.ToString("C2"));
                ComposeKpiBox(row.RelativeItem(), "Avg / Priced Service", pricedCount > 0 ? avgCost.ToString("C2") : "—");
            });
        }

        /// <summary>
        /// Renders a single bordered KPI metric tile with a muted label and bold figure.
        /// </summary>
        private static void ComposeKpiBox(IContainer container, string label, string value)
        {
            container.Border(1).BorderColor(BorderLight).Background(Colors.White).Padding(10).Column(col =>
            {
                col.Item().Text(label).FontSize(8).FontColor(SlateMuted);
                col.Item().PaddingTop(3).Text(value).FontSize(13).Bold().FontColor(SlateDark);
            });
        }

        /// <summary>
        /// Renders proportional horizontal bars illustrating maintenance spend across the top six categories.
        /// </summary>
        private static void ComposeCategoryBreakdown(ColumnDescriptor content, List<VehicleMaintenanceRecord> records, string accentHex)
        {
            var breakdown = records
                .Where(r => r.Cost.HasValue && r.Cost.Value > 0)
                .GroupBy(r => string.IsNullOrWhiteSpace(r.Category) ? "General" : r.Category)
                .Select(g => new { Category = g.Key, Total = g.Sum(r => r.Cost ?? 0m), Count = g.Count() })
                .OrderByDescending(x => x.Total)
                .ToList();

            decimal grandTotal = breakdown.Sum(x => x.Total);
            if (grandTotal <= 0)
            {
                return;
            }

            content.Item().Border(1).BorderColor(BorderLight).Padding(10).Column(col =>
            {
                col.Spacing(5);
                col.Item().Text("SPEND BY CATEGORY").FontSize(8).Bold().LetterSpacing(0.06f).FontColor(SlateMuted);

                foreach (var item in breakdown.Take(6))
                {
                    float pct = (float)(item.Total / grandTotal);
                    col.Item().Row(r =>
                    {
                        r.ConstantItem(135).Text($"{item.Category} ({item.Count})").FontSize(8.5f);

                        // Split the horizontal bar proportionally between filled category color and empty track.
                        r.RelativeItem().AlignMiddle().PaddingHorizontal(8).Height(8).Background(BorderLight).Row(bar =>
                        {
                            float filled = Math.Clamp(pct * 100f, 2f, 100f);
                            bar.RelativeItem(filled).Background(MaintenanceCategories.GetMetadata(item.Category).HexColor);
                            if (filled < 100f)
                            {
                                bar.RelativeItem(100f - filled);
                            }
                        });
                        r.ConstantItem(95).AlignRight().Text($"{item.Total:C2} ({pct:P0})").FontSize(8.5f).SemiBold();
                    });
                }
            });
        }

        /// <summary>
        /// Renders an amber callout box listing active upcoming or overdue maintenance reminders for the vehicle.
        /// </summary>
        private static void ComposeUpcomingSection(ColumnDescriptor content, List<VehicleMaintenanceRecord> reminders, int currentMileage, string unit)
        {
            content.Item().Border(1).BorderColor("#FDE68A").Background("#FFFBEB").Padding(10).Column(col =>
            {
                col.Spacing(4);
                col.Item().Text("UPCOMING / SCHEDULED MAINTENANCE").FontSize(8).Bold().LetterSpacing(0.06f).FontColor("#92400E");

                foreach (VehicleMaintenanceRecord r in reminders.Take(8))
                {
                    var parts = new List<string>();
                    if (r.NextDueDate.HasValue)
                    {
                        parts.Add($"Due {r.NextDueDate.Value:MMM d, yyyy}");
                    }
                    if (r.NextDueMileage.HasValue)
                    {
                        int remaining = r.NextDueMileage.Value - currentMileage;
                        string delta = remaining < 0
                            ? $"overdue by {Math.Abs(remaining):N0} {unit}"
                            : $"at {r.NextDueMileage.Value:N0} {unit}";
                        parts.Add(delta);
                    }

                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text($"• {r.MaintenancePerformed}").FontSize(8.5f).SemiBold().FontColor("#78350F");
                        row.ConstantItem(180).AlignRight().Text(string.Join("  |  ", parts)).FontSize(8.5f).FontColor("#92400E");
                    });
                }
            });
        }

        /// <summary>
        /// Renders the paginated maintenance history table with alternating row shading, optional parts/notes/attachments
        /// sub-lines, and a bottom grand-total spend row.
        /// </summary>
        private static void ComposeMaintenanceTable(ColumnDescriptor content, List<VehicleMaintenanceRecord> records, ReportOptions options, string unit, bool showSectionHeading = true)
        {
            if (showSectionHeading)
            {
                content.Item().Text($"Maintenance History ({records.Count} {(records.Count == 1 ? "Record" : "Records")})")
                    .Bold()
                    .FontSize(12)
                    .FontColor(SlateDark);
            }

            if (records.Count == 0)
            {
                content.Item().Border(1).BorderColor(BorderLight).Padding(16).AlignCenter()
                    .Text("No maintenance records match the selected filters.")
                    .FontColor(SlateMuted)
                    .Italic();
                return;
            }

            content.Item().Table(table =>
            {
                table.ColumnsDefinition(cols =>
                {
                    cols.ConstantColumn(68);
                    cols.ConstantColumn(70);
                    cols.ConstantColumn(86);
                    cols.RelativeColumn();
                    cols.ConstantColumn(68);
                });

                // Header repeats automatically at the top of subsequent pages when the table spans multiple pages.
                table.Header(header =>
                {
                    HeaderCell(header.Cell(), "Date");
                    HeaderCell(header.Cell(), $"Odometer ({unit})", right: true);
                    HeaderCell(header.Cell(), "Category");
                    HeaderCell(header.Cell(), "Service Performed & Details");
                    HeaderCell(header.Cell(), "Cost", right: true);
                });

                int rowIndex = 0;
                foreach (VehicleMaintenanceRecord record in records)
                {
                    string bg = rowIndex % 2 == 1 ? SurfaceLight : Colors.White;

                    BodyCell(table.Cell(), bg).Text(record.ServiceDate.ToString("yyyy-MM-dd")).SemiBold().FontSize(8.5f);
                    BodyCell(table.Cell(), bg).AlignRight().Text(record.Mileage.ToString("N0")).FontSize(8.5f);
                    BodyCell(table.Cell(), bg).Text(string.IsNullOrWhiteSpace(record.Category) ? "General" : record.Category)
                        .FontSize(8)
                        .SemiBold()
                        .FontColor(MaintenanceCategories.GetMetadata(record.Category).HexColor);

                    BodyCell(table.Cell(), bg).Column(detail =>
                    {
                        detail.Spacing(2);
                        detail.Item().Text(record.MaintenancePerformed).SemiBold().FontSize(9);

                        if (!string.IsNullOrWhiteSpace(record.ServiceProvider))
                        {
                            detail.Item().Text($"Provider: {record.ServiceProvider}").FontSize(8).FontColor(SlateMuted);
                        }

                        if (options.IncludeNotesAndParts && !string.IsNullOrWhiteSpace(record.PartsUsed))
                        {
                            detail.Item().Text($"Parts: {record.PartsUsed}").FontSize(8).FontColor(SlateMedium);
                        }

                        if (options.IncludeNotesAndParts && !string.IsNullOrWhiteSpace(record.Notes))
                        {
                            detail.Item().Text(t =>
                            {
                                t.DefaultTextStyle(x => x.FontSize(8).FontColor(SlateMuted));
                                AppendLinkifiedText(t, record.Notes);
                            });
                        }

                        if (options.IncludeNotesAndParts && record.HasAttachments)
                        {
                            string files = string.Join(", ", record.Attachments.Select(a => a.FileName));
                            detail.Item().Text($"Attachments ({record.Attachments.Count}): {files}")
                                .FontSize(7.5f)
                                .Italic()
                                .FontColor(SlateMuted);
                        }
                    });

                    BodyCell(table.Cell(), bg).AlignRight().Text(record.Cost.HasValue ? record.Cost.Value.ToString("C2") : "—")
                        .SemiBold()
                        .FontSize(8.5f);

                    rowIndex++;
                }

                // Grand total summary row spanning the table width.
                decimal sum = records.Sum(r => r.Cost ?? 0m);
                table.Cell().ColumnSpan(4).BorderTop(1.5f).BorderColor(SlateDark).Background(SurfaceLight).Padding(7)
                    .AlignRight().Text("Total Maintenance Spend").Bold().FontSize(9);
                table.Cell().BorderTop(1.5f).BorderColor(SlateDark).Background(SurfaceLight).Padding(7)
                    .AlignRight().Text(sum.ToString("C2")).Bold().FontSize(9.5f);
            });
        }

        /// <summary>
        /// Renders freeform text inside a QuestPDF <see cref="TextDescriptor"/>, turning any embedded HTTP/HTTPS
        /// URLs into clickable blue underlined PDF hyperlinks.
        /// </summary>
        private static void AppendLinkifiedText(TextDescriptor text, string input)
        {
            foreach (TextSegment segment in UrlLinkParser.Tokenize(input))
            {
                if (segment.Uri is not null)
                {
                    text.Hyperlink(segment.Text, segment.Uri.AbsoluteUri).FontColor("#2563EB").Underline();
                }
                else
                {
                    text.Span(segment.Text);
                }
            }
        }

        /// <summary>Styles a dark table header cell with optional right alignment.</summary>
        private static void HeaderCell(IContainer cell, string text, bool right = false)
        {
            IContainer styled = cell.Background(SlateDark).PaddingVertical(6).PaddingHorizontal(6);
            if (right)
            {
                styled.AlignRight().Text(text).FontSize(8).Bold().FontColor(Colors.White);
            }
            else
            {
                styled.Text(text).FontSize(8).Bold().FontColor(Colors.White);
            }
        }

        /// <summary>Applies standard padding, alternating background tint, and subtle bottom border to a body cell.</summary>
        private static IContainer BodyCell(IContainer cell, string backgroundHex)
        {
            return cell.Background(backgroundHex)
                .BorderBottom(0.5f)
                .BorderColor(BorderLight)
                .PaddingVertical(6)
                .PaddingHorizontal(6);
        }

        /// <summary>
        /// Applies optional <see cref="ReportOptions.StartDate"/> and <see cref="ReportOptions.EndDate"/> filters
        /// and sorts records newest-first.
        /// </summary>
        private static List<VehicleMaintenanceRecord> FilterRecords(IEnumerable<VehicleMaintenanceRecord> records, ReportOptions options)
        {
            IEnumerable<VehicleMaintenanceRecord> query = records;

            if (options.StartDate.HasValue)
            {
                DateTime start = options.StartDate.Value.Date;
                query = query.Where(r => r.ServiceDate.Date >= start);
            }

            if (options.EndDate.HasValue)
            {
                DateTime end = options.EndDate.Value.Date;
                query = query.Where(r => r.ServiceDate.Date <= end);
            }

            return query.OrderByDescending(r => r.ServiceDate).ThenByDescending(r => r.Mileage).ToList();
        }

        /// <summary>Builds a human-readable header subtitle describing the active report date range.</summary>
        private static string BuildDateRangeLabel(ReportOptions options)
        {
            if (options.StartDate.HasValue && options.EndDate.HasValue)
            {
                return $"Service period: {options.StartDate.Value:MMM d, yyyy} – {options.EndDate.Value:MMM d, yyyy}";
            }

            if (options.StartDate.HasValue)
            {
                return $"Service records from {options.StartDate.Value:MMM d, yyyy} onward";
            }

            if (options.EndDate.HasValue)
            {
                return $"Service records through {options.EndDate.Value:MMM d, yyyy}";
            }

            return "Complete Maintenance History";
        }

        /// <summary>Ensures the parent directory for <paramref name="filePath"/> exists prior to PDF generation.</summary>
        private static void EnsureParentDirectory(string filePath)
        {
            string? directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }
        }
    }
}
