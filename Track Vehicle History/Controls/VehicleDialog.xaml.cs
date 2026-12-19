using Microsoft.UI.Xaml.Controls;
using System;
using System.Globalization;
using System.Linq;
using Track_Vehicle_History.Models;

namespace Track_Vehicle_History.Controls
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
            YearBox.PlaceholderText = $"e.g., {DateTime.Now.Year}";

            if (existing is not null)
            {
                // Populate fields from a metadata clone so cancelling never mutates the live Vehicle object.
                Title = "Edit Vehicle";
                PrimaryButtonText = "Save Changes";
                ResultVehicle = existing.CloneMetadata();

                NameBox.Text = existing.Name;
                YearBox.Text = existing.Year > 0 ? existing.Year.ToString(CultureInfo.InvariantCulture) : string.Empty;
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

                YearBox.Text = string.Empty;
                MileageBox.Value = double.NaN;
                PurchasePriceBox.Value = double.NaN;
                FuelTypeCombo.SelectedIndex = 0;
                AccentColorCombo.SelectedIndex = 0;
            }
        }

        /// <summary>Restricts the Year input box to ASCII digits (0-9) while allowing clearing the field.</summary>
        private void YearBox_BeforeTextChanging(TextBox sender, TextBoxBeforeTextChangingEventArgs args)
        {
            if (args.NewText.Any(c => !char.IsAsciiDigit(c)))
            {
                args.Cancel = true;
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

            int parsedYear = 0;
            string yearText = YearBox.Text.Trim();
            if (!string.IsNullOrEmpty(yearText))
            {
                if (!int.TryParse(yearText, NumberStyles.None, CultureInfo.InvariantCulture, out parsedYear)
                    || parsedYear < 1900
                    || parsedYear > 2100)
                {
                    ShowValidationError("Year must be a 4-digit number between 1900 and 2100.");
                    args.Cancel = true;
                    return;
                }
            }

            if (!TryReadNumberBox(MileageBox, out double? mileage) || (mileage.HasValue && mileage.Value < 0))
            {
                ShowValidationError("Please enter a valid non-negative odometer reading.");
                args.Cancel = true;
                return;
            }

            if (!TryReadNumberBox(PurchasePriceBox, out double? purchasePrice) || (purchasePrice.HasValue && purchasePrice.Value < 0))
            {
                ShowValidationError("Please enter a valid non-negative purchase price.");
                args.Cancel = true;
                return;
            }

            ValidationInfoBar.IsOpen = false;

            ResultVehicle.Name = name;
            ResultVehicle.Year = parsedYear;
            ResultVehicle.Make = MakeBox.Text.Trim();
            ResultVehicle.Model = ModelBox.Text.Trim();
            ResultVehicle.Vin = VinBox.Text.Trim().ToUpperInvariant();
            ResultVehicle.LicensePlate = LicensePlateBox.Text.Trim().ToUpperInvariant();
            ResultVehicle.Engine = EngineBox.Text.Trim();
            ResultVehicle.Color = ColorBox.Text.Trim();
            ResultVehicle.FuelType = FuelTypeCombo.SelectedItem as string ?? "Gasoline";
            ResultVehicle.AccentColor = AccentColorCombo.SelectedItem as string ?? "Ocean Blue";
            ResultVehicle.CurrentMileage = mileage.HasValue ? (int)Math.Round(mileage.Value) : null;
            ResultVehicle.PurchaseDate = PurchaseDatePicker.Date;
            ResultVehicle.PurchasePrice = purchasePrice.HasValue ? Math.Round((decimal)purchasePrice.Value, 2) : null;
            ResultVehicle.Notes = NotesBox.Text.Trim();
        }

        /// <summary>
        /// Reads the numeric value from a <see cref="NumberBox"/>, parsing <see cref="NumberBox.Text"/> directly
        /// so values typed just before submitting the dialog are not lost if focus has not left the control.
        /// </summary>
        private static bool TryReadNumberBox(NumberBox box, out double? value)
        {
            string raw = box.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(raw))
            {
                value = null;
                return true;
            }

            if (double.TryParse(raw, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out double parsed)
                || double.TryParse(raw, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out parsed))
            {
                if (double.IsNaN(parsed) || double.IsInfinity(parsed))
                {
                    value = null;
                    return false;
                }

                value = parsed;
                return true;
            }

            value = null;
            return false;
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
