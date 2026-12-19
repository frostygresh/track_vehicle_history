using Microsoft.UI.Xaml.Controls;
using System;
using System.Linq;
using Track_Vechicle_History.Models;

namespace Track_Vechicle_History.Controls
{
    /// <summary>
    /// Modal dialog for creating a new <see cref="Vehicle"/> or editing an existing vehicle's profile metadata.
    /// Validates required and numeric inputs inline before allowing submission.
    /// </summary>
    public sealed partial class VehicleDialog : ContentDialog
    {
        /// <summary>
        /// Gets the validated vehicle profile populated when the user confirms the dialog.
        /// </summary>
        public Vehicle ResultVehicle { get; private set; }

        /// <summary>
        /// Initializes a new instance of <see cref="VehicleDialog"/>.
        /// </summary>
        /// <param name="settings">Active app settings used to label the odometer field (<c>mi</c> or <c>km</c>).</param>
        /// <param name="existing">
        /// Optional existing vehicle to edit; when <c>null</c>, the dialog opens in Add New Vehicle mode.
        /// </param>
        public VehicleDialog(AppSettings settings, Vehicle? existing = null)
        {
            InitializeComponent();

            FuelTypeCombo.ItemsSource = MaintenanceCategories.FuelTypes;
            AccentColorCombo.ItemsSource = MaintenanceCategories.VehicleAccentColors.Select(c => c.Name).ToList();
            MileageBox.Header = $"Current Odometer ({settings.DistanceUnitShort})";

            if (existing is not null)
            {
                // Populate fields from a metadata clone so cancelling never mutates the live Vehicle object.
                Title = "Edit Vehicle";
                PrimaryButtonText = "Save Changes";
                ResultVehicle = existing.CloneMetadata();

                NameBox.Text = existing.Name;
                YearBox.Value = existing.Year > 0 ? existing.Year : double.NaN;
                MakeBox.Text = existing.Make;
                ModelBox.Text = existing.Model;
                VinBox.Text = existing.Vin;
                LicensePlateBox.Text = existing.LicensePlate;
                EngineBox.Text = existing.Engine;
                ColorBox.Text = existing.Color;
                FuelTypeCombo.SelectedItem = MaintenanceCategories.FuelTypes.Contains(existing.FuelType)
                    ? existing.FuelType
                    : MaintenanceCategories.FuelTypes[0];
                AccentColorCombo.SelectedItem = MaintenanceCategories.VehicleAccentColors.Any(c => c.Name == existing.AccentColor)
                    ? existing.AccentColor
                    : MaintenanceCategories.VehicleAccentColors[0].Name;
                MileageBox.Value = existing.CurrentMileage.HasValue ? existing.CurrentMileage.Value : double.NaN;
                PurchaseDatePicker.Date = existing.PurchaseDate;
                PurchasePriceBox.Value = existing.PurchasePrice.HasValue ? (double)existing.PurchasePrice.Value : double.NaN;
                NotesBox.Text = existing.Notes;
            }
            else
            {
                // Initialize empty numeric boxes with NaN so WinUI NumberBox displays placeholder text cleanly.
                Title = "Add New Vehicle";
                PrimaryButtonText = "Add Vehicle";
                ResultVehicle = new Vehicle();

                YearBox.Value = double.NaN;
                MileageBox.Value = double.NaN;
                PurchasePriceBox.Value = double.NaN;
                FuelTypeCombo.SelectedIndex = 0;
                AccentColorCombo.SelectedIndex = 0;
            }
        }

        /// <summary>
        /// Validates form fields and populates <see cref="ResultVehicle"/>; cancels dialog closure if any input is invalid.
        /// </summary>
        private void ContentDialog_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
            string name = NameBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                ShowValidationError("Please enter a vehicle name (for example, \"Daily Truck\" or \"Civic\").");
                args.Cancel = true;
                return;
            }

            if (!double.IsNaN(YearBox.Value))
            {
                int y = (int)Math.Round(YearBox.Value);
                if (y < 1900 || y > 2100)
                {
                    ShowValidationError("Year must be between 1900 and 2100.");
                    args.Cancel = true;
                    return;
                }
            }

            if (!double.IsNaN(MileageBox.Value) && MileageBox.Value < 0)
            {
                ShowValidationError("Odometer reading cannot be negative.");
                args.Cancel = true;
                return;
            }

            ValidationInfoBar.IsOpen = false;

            ResultVehicle.Name = name;
            ResultVehicle.Year = double.IsNaN(YearBox.Value) ? 0 : (int)Math.Round(YearBox.Value);
            ResultVehicle.Make = MakeBox.Text.Trim();
            ResultVehicle.Model = ModelBox.Text.Trim();
            ResultVehicle.Vin = VinBox.Text.Trim().ToUpperInvariant();
            ResultVehicle.LicensePlate = LicensePlateBox.Text.Trim().ToUpperInvariant();
            ResultVehicle.Engine = EngineBox.Text.Trim();
            ResultVehicle.Color = ColorBox.Text.Trim();
            ResultVehicle.FuelType = FuelTypeCombo.SelectedItem as string ?? "Gasoline";
            ResultVehicle.AccentColor = AccentColorCombo.SelectedItem as string ?? "Ocean Blue";
            ResultVehicle.CurrentMileage = double.IsNaN(MileageBox.Value) ? null : (int)Math.Round(MileageBox.Value);
            ResultVehicle.PurchaseDate = PurchaseDatePicker.Date;
            ResultVehicle.PurchasePrice = double.IsNaN(PurchasePriceBox.Value) ? null : Math.Round((decimal)PurchasePriceBox.Value, 2);
            ResultVehicle.Notes = NotesBox.Text.Trim();
        }

        /// <summary>Displays an inline validation error banner at the top of the dialog.</summary>
        /// <param name="message">Explanation of the invalid or missing field.</param>
        private void ShowValidationError(string message)
        {
            ValidationInfoBar.Title = "Missing or Invalid Field";
            ValidationInfoBar.Message = message;
            ValidationInfoBar.IsOpen = true;
        }
    }
}
