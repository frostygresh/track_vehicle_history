using System;
using System.Collections.Generic;
using Track_Vechicle_History.Models;

namespace Track_Vechicle_History.Services
{
    /// <summary>
    /// Builds a realistic multi-vehicle sample dataset so users can explore dashboards,
    /// reminders (overdue, due soon, scheduled), cost summaries, and PDF reports immediately.
    /// </summary>
    public static class SampleDataProvider
    {
        /// <summary>
        /// Generates two sample vehicles with dated maintenance records relative to today's date
        /// so overdue, due-soon, and future scheduled reminders are all represented.
        /// </summary>
        /// <returns>A list containing two populated <see cref="Vehicle"/> instances.</returns>
        public static List<Vehicle> CreateSampleFleet()
        {
            DateTimeOffset today = DateTimeOffset.Now.Date;

            var truck = new Vehicle
            {
                Name = "Daily Truck",
                Year = 2021,
                Make = "Ford",
                Model = "F-150 Lariat",
                Vin = "1FTFW1E8XMFA12345",
                LicensePlate = "TRK-4821",
                Color = "Antimatter Blue",
                Engine = "3.5L V6 EcoBoost",
                FuelType = "Gasoline",
                CurrentMileage = 48750,
                PurchaseDate = today.AddYears(-3).AddMonths(-2),
                PurchasePrice = 52400m,
                AccentColor = "Ocean Blue",
                Notes = "Uses 5W-30 full synthetic oil (6 quarts). Towing package equipped.",
                MaintenanceRecords = new List<VehicleMaintenanceRecord>
                {
                    new()
                    {
                        ServiceDate = today.AddDays(-24),
                        Mileage = 48120,
                        Category = "Oil & Fluids",
                        MaintenancePerformed = "Full Synthetic Oil & Filter Change",
                        Cost = 94.50m,
                        ServiceProvider = "DIY / Self",
                        PartsUsed = "Mobil 1 5W-30 (6qt), Motorcraft FL-500S",
                        Notes = "Checked differential fluid and tire pressures (35 PSI all around). No leaks observed.",
                        NextDueDate = today.AddMonths(5),
                        NextDueMileage = 53120
                    },
                    new()
                    {
                        ServiceDate = today.AddMonths(-3),
                        Mileage = 45200,
                        Category = "Tires & Wheels",
                        MaintenancePerformed = "Tire Rotation, Balance & Alignment Check",
                        Cost = 115.00m,
                        ServiceProvider = "Discount Tire",
                        PartsUsed = "Wheel weights",
                        Notes = "Tread depth 7/32 front, 8/32 rear. Even wear pattern.",
                        NextDueDate = today.AddDays(12),
                        NextDueMileage = 51200
                    },
                    new()
                    {
                        ServiceDate = today.AddMonths(-7),
                        Mileage = 41800,
                        Category = "Brakes",
                        MaintenancePerformed = "Front Brake Pads & Rotors Replacement",
                        Cost = 468.90m,
                        ServiceProvider = "Metro Auto Care",
                        PartsUsed = "Wagner ThermoQuiet Ceramic Pads, Coated Front Rotors",
                        Notes = "Flushed brake fluid and lubricated caliper slide pins. Rear pads at 60%."
                    },
                    new()
                    {
                        ServiceDate = today.AddMonths(-11),
                        Mileage = 38400,
                        Category = "Filters",
                        MaintenancePerformed = "Engine & Cabin Air Filter Replacement",
                        Cost = 58.25m,
                        ServiceProvider = "DIY / Self",
                        PartsUsed = "Motorcraft FA-1883, FP-79",
                        Notes = "Old cabin filter was dusty after summer road trips.",
                        NextDueDate = today.AddDays(-5),
                        NextDueMileage = 53400
                    }
                }
            };

            var suv = new Vehicle
            {
                Name = "Family SUV",
                Year = 2023,
                Make = "Toyota",
                Model = "RAV4 Hybrid XSE",
                Vin = "2T3E6RFV9PW098765",
                LicensePlate = "FAM-902",
                Color = "Silver Sky Metallic",
                Engine = "2.5L I4 Hybrid AWD",
                FuelType = "Hybrid",
                CurrentMileage = 26400,
                PurchaseDate = today.AddYears(-2),
                PurchasePrice = 39850m,
                AccentColor = "Emerald",
                Notes = "0W-16 synthetic oil. Check hybrid battery cooling intake filter every 15k miles.",
                MaintenanceRecords = new List<VehicleMaintenanceRecord>
                {
                    new()
                    {
                        ServiceDate = today.AddDays(-48),
                        Mileage = 25100,
                        Category = "Oil & Fluids",
                        MaintenancePerformed = "25,000 Mile Service & Oil Change",
                        Cost = 128.00m,
                        ServiceProvider = "Toyota Service Center",
                        PartsUsed = "Toyota 0W-16 Full Synthetic, OEM Filter",
                        Notes = "Cleaned hybrid battery intake mesh filter. Multi-point inspection all green.",
                        NextDueDate = today.AddMonths(4),
                        NextDueMileage = 30100
                    },
                    new()
                    {
                        ServiceDate = today.AddMonths(-6),
                        Mileage = 19800,
                        Category = "Inspection & Emissions",
                        MaintenancePerformed = "Annual State Safety Inspection",
                        Cost = 35.00m,
                        ServiceProvider = "Quick Check Inspection",
                        Notes = "Passed with no issues.",
                        NextDueDate = today.AddMonths(6)
                    },
                    new()
                    {
                        ServiceDate = today.AddMonths(-9),
                        Mileage = 16500,
                        Category = "Body & Exterior",
                        MaintenancePerformed = "Front & Rear Wiper Blade Replacement",
                        Cost = 44.80m,
                        ServiceProvider = "DIY / Self",
                        PartsUsed = "Bosch Icon 26A / 16A, OEM Rear Insert",
                        Notes = "Replaced ahead of rainy season."
                    }
                }
            };

            return new List<Vehicle> { truck, suv };
        }
    }
}
