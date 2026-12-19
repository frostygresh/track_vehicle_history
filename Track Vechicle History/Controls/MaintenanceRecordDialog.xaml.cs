using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Track_Vechicle_History.Converters;
using Track_Vechicle_History.Models;
using Track_Vechicle_History.Services;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace Track_Vechicle_History.Controls
{
    /// <summary>
    /// Presentation model for a clickable URL chip detected inside the dialog's Notes &amp; Observations field.
    /// </summary>
    public sealed class DialogNoteLinkItem
    {
        /// <summary>Gets the validated HTTP/HTTPS target URI.</summary>
        public required Uri Uri { get; init; }
        /// <summary>Gets the display URL label shown on the chip.</summary>
        public required string DisplayText { get; init; }
        /// <summary>Gets the hover tooltip showing the full destination URL.</summary>
        public required string TooltipText { get; init; }
    }

    /// <summary>
    /// Presentation row model for an attached document inside <see cref="MaintenanceRecordDialog"/>.
    /// </summary>
    public sealed class DialogAttachmentItem
    {
        /// <summary>Gets the underlying attachment metadata.</summary>
        public required MaintenanceAttachment Attachment { get; init; }
        /// <summary>Gets the display filename.</summary>
        public required string FileName { get; init; }
        /// <summary>Gets the formatted file size label.</summary>
        public required string SizeText { get; init; }
        /// <summary>Gets the Segoe Fluent Icons glyph representing the file type.</summary>
        public required string Glyph { get; init; }
        /// <summary>Gets the color brush matching the file type.</summary>
        public required SolidColorBrush AccentBrush { get; init; }
    }

    /// <summary>
    /// Modal dialog for logging a new maintenance record, editing an existing record, or pre-filling a record
    /// from a completed reminder or duplicate entry. Supports service presets, reminder intervals, and document attachments
    /// via file picker or drag-and-drop.
    /// </summary>
    public sealed partial class MaintenanceRecordDialog : ContentDialog
    {
        private readonly IReadOnlyList<string> _knownProviders;
        private readonly AppSettings _settings;
        private readonly AttachmentStorageService _attachmentStorage = App.Garage.AttachmentStorage;
        private readonly List<MaintenanceAttachment> _attachments = new();

        // Tracks files imported during this dialog session so they can be cleaned up if the user clicks Cancel.
        private readonly List<MaintenanceAttachment> _newlyImportedInSession = new();
        private bool _saved;

        /// <summary>
        /// Gets the validated maintenance record populated when the user confirms the dialog.
        /// </summary>
        public VehicleMaintenanceRecord ResultRecord { get; private set; }

        /// <summary>
        /// Initializes a new instance of <see cref="MaintenanceRecordDialog"/>.
        /// </summary>
        /// <param name="vehicle">The vehicle being serviced.</param>
        /// <param name="settings">Active application preferences for unit labels and quick-interval buttons.</param>
        /// <param name="knownProviders">Distinct historical shop/provider names for AutoSuggestBox completion.</param>
        /// <param name="existing">Optional source record used either for editing or pre-filling a new entry.</param>
        /// <param name="isEditMode">
        /// When <c>true</c>, edits <paramref name="existing"/> (preserving ID, date, notes, and attachments);
        /// when <c>false</c> with a non-null <paramref name="existing"/>, creates a fresh pre-filled record.
        /// </param>
        public MaintenanceRecordDialog(
            Vehicle vehicle,
            AppSettings settings,
            IReadOnlyList<string> knownProviders,
            VehicleMaintenanceRecord? existing = null,
            bool isEditMode = false)
        {
            InitializeComponent();
            _settings = settings;
            _knownProviders = knownProviders;

            // Localize odometer labels and quick-interval buttons to Miles or Kilometers.
            string unit = settings.DistanceUnitShort;
            MileageBox.Header = $"Odometer ({unit}) *";
            NextDueMileageBox.Header = $"Next Due Odometer ({unit})";
            AddDist5kBtn.Content = settings.DistanceUnit == DistanceUnit.Miles ? "+5,000 mi" : "+8,000 km";
            AddDist5kBtn.Tag = settings.DistanceUnit == DistanceUnit.Miles ? "5000" : "8000";
            AddDist10kBtn.Content = settings.DistanceUnit == DistanceUnit.Miles ? "+10,000 mi" : "+15,000 km";
            AddDist10kBtn.Tag = settings.DistanceUnit == DistanceUnit.Miles ? "10000" : "15000";

            CategoryCombo.ItemsSource = MaintenanceCategories.Names;
            PresetCombo.ItemsSource = MaintenanceCategories.QuickPresets.Select(p => p.Title).ToList();

            if (existing is not null && isEditMode)
            {
                // Edit mode: clone all fields and existing attachment metadata so Cancel leaves original state untouched.
                Title = $"Edit Maintenance — {vehicle.Name}";
                PrimaryButtonText = "Save Changes";
                ResultRecord = existing.Clone();

                ServiceDatePicker.Date = existing.ServiceDate;
                MileageBox.Value = existing.Mileage;
                CategoryCombo.SelectedItem = MaintenanceCategories.Names.Contains(existing.Category)
                    ? existing.Category
                    : "General";
                CostBox.Value = existing.Cost.HasValue ? (double)existing.Cost.Value : double.NaN;
                MaintenanceBox.Text = existing.MaintenancePerformed;
                ProviderBox.Text = existing.ServiceProvider;
                PartsBox.Text = existing.PartsUsed;
                NotesBox.Text = existing.Notes;
                NextDueDatePicker.Date = existing.NextDueDate;
                NextDueMileageBox.Value = existing.NextDueMileage.HasValue ? existing.NextDueMileage.Value : double.NaN;

                foreach (MaintenanceAttachment att in existing.Attachments)
                {
                    _attachments.Add(att.Clone());
                }
            }
            else if (existing is not null)
            {
                // Pre-filled new record (duplicate or completing a reminder): intentionally starts with an empty
                // attachment list so new records never share stored receipt files with older records.
                Title = $"Log Maintenance — {vehicle.Name}";
                PrimaryButtonText = "Save Record";
                ResultRecord = new VehicleMaintenanceRecord();

                ServiceDatePicker.Date = DateTimeOffset.Now;
                MileageBox.Value = vehicle.LatestMileage > 0 ? vehicle.LatestMileage : existing.Mileage;
                CategoryCombo.SelectedItem = MaintenanceCategories.Names.Contains(existing.Category)
                    ? existing.Category
                    : "General";
                CostBox.Value = existing.Cost.HasValue ? (double)existing.Cost.Value : double.NaN;
                MaintenanceBox.Text = existing.MaintenancePerformed;
                ProviderBox.Text = existing.ServiceProvider;
                PartsBox.Text = existing.PartsUsed;
                NotesBox.Text = string.Empty;
                NextDueDatePicker.Date = null;
                NextDueMileageBox.Value = double.NaN;
            }
            else
            {
                // Fresh record mode: default date to today and pre-populate odometer with the vehicle's latest mileage.
                Title = $"Log Maintenance — {vehicle.Name}";
                PrimaryButtonText = "Add Record";
                ResultRecord = new VehicleMaintenanceRecord();

                ServiceDatePicker.Date = DateTimeOffset.Now;
                MileageBox.Value = vehicle.LatestMileage > 0 ? vehicle.LatestMileage : double.NaN;
                MileageBox.PlaceholderText = vehicle.LatestMileage > 0
                    ? $"Last: {vehicle.LatestMileage:N0}"
                    : "Enter odometer";
                CategoryCombo.SelectedItem = "General";
                CostBox.Value = double.NaN;
                NextDueDatePicker.Date = null;
                NextDueMileageBox.Value = double.NaN;
            }

            RefreshAttachmentsList();
            RefreshDetectedNoteLinks();
        }

        /// <summary>Updates the clickable link chips whenever the user types or pastes URLs into Notes &amp; Observations.</summary>
        private void NotesBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            RefreshDetectedNoteLinks();
        }

        /// <summary>Extracts validated web URLs from <c>NotesBox</c> and displays them as clickable launch chips.</summary>
        private void RefreshDetectedNoteLinks()
        {
            List<TextSegment> links = UrlLinkParser.ExtractLinks(NotesBox.Text);
            NotesLinksContainer.Visibility = links.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            NotesLinksRepeater.ItemsSource = links.Select(l => new DialogNoteLinkItem
            {
                Uri = l.Uri!,
                DisplayText = l.Text,
                TooltipText = $"Open {l.Uri!.AbsoluteUri}"
            }).ToList();
        }

        /// <summary>Launches the clicked URL from the detected note-link chips in the user's default web browser.</summary>
        private async void NoteLinkChip_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: Uri uri })
            {
                await LinkifiedText.OpenWebUriAsync(uri);
            }
        }

        /// <summary>Rebinds the dialog's attachment repeater and updates the section count header and empty caption.</summary>
        private void RefreshAttachmentsList()
        {
            AttachmentsHeaderText.Text = _attachments.Count > 0
                ? $"Documents & Receipts ({_attachments.Count})"
                : "Documents & Receipts";

            NoAttachmentsText.Visibility = _attachments.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            AttachmentsRepeater.Visibility = _attachments.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

            AttachmentsRepeater.ItemsSource = _attachments.Select(a => new DialogAttachmentItem
            {
                Attachment = a,
                FileName = a.FileName,
                SizeText = a.FileSizeDisplay,
                Glyph = a.Glyph,
                AccentBrush = UiColorHelper.BrushFromHex(a.AccentHex)
            }).ToList();
        }

        /// <summary>Opens a multi-select native file picker and imports chosen documents into managed storage.</summary>
        private async void AttachFilesButton_Click(object sender, RoutedEventArgs e)
        {
            if (App.MainAppWindow is null)
            {
                return;
            }

            try
            {
                var picker = new FileOpenPicker
                {
                    SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                    ViewMode = PickerViewMode.List
                };
                picker.FileTypeFilter.Add("*");

                // WinUI 3 desktop pickers must be associated with the parent HWND before invoking Pick*Async.
                IntPtr hwnd = WindowNative.GetWindowHandle(App.MainAppWindow);
                InitializeWithWindow.Initialize(picker, hwnd);

                IReadOnlyList<StorageFile> files = await picker.PickMultipleFilesAsync();
                if (files is null || files.Count == 0)
                {
                    return;
                }

                await ImportFilePathsAsync(files.Select(f => f.Path));
            }
            catch (Exception ex)
            {
                ShowValidationError($"Could not attach file: {ex.Message}");
            }
        }

        /// <summary>Accepts dragged filesystem items over the Documents &amp; Receipts drop zone.</summary>
        private void AttachmentsDropZone_DragOver(object sender, DragEventArgs e)
        {
            if (e.DataView.Contains(StandardDataFormats.StorageItems))
            {
                e.AcceptedOperation = DataPackageOperation.Copy;
                e.DragUIOverride.Caption = "Attach to maintenance record";
            }
        }

        /// <summary>Imports any files dropped onto the Documents &amp; Receipts section.</summary>
        private async void AttachmentsDropZone_Drop(object sender, DragEventArgs e)
        {
            if (!e.DataView.Contains(StandardDataFormats.StorageItems))
            {
                return;
            }

            // Acquire a deferral because reading dropped storage items completes asynchronously.
            DragOperationDeferral deferral = e.GetDeferral();
            try
            {
                IReadOnlyList<IStorageItem> items = await e.DataView.GetStorageItemsAsync();
                var filePaths = items.OfType<StorageFile>().Select(f => f.Path).ToList();
                if (filePaths.Count > 0)
                {
                    await ImportFilePathsAsync(filePaths);
                }
            }
            catch (Exception ex)
            {
                ShowValidationError($"Could not import dropped file: {ex.Message}");
            }
            finally
            {
                deferral.Complete();
            }
        }

        /// <summary>
        /// Copies each file in <paramref name="paths"/> into managed attachment storage and records them in the
        /// pending session list so they can be rolled back if the user cancels the dialog.
        /// </summary>
        private async Task ImportFilePathsAsync(IEnumerable<string> paths)
        {
            foreach (string path in paths)
            {
                MaintenanceAttachment imported = await _attachmentStorage.ImportFileAsync(path);
                _attachments.Add(imported);
                _newlyImportedInSession.Add(imported);
            }

            ValidationInfoBar.IsOpen = false;
            RefreshAttachmentsList();
        }

        /// <summary>Opens an attached document directly in its default Windows viewer for preview.</summary>
        private void OpenAttachment_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: MaintenanceAttachment attachment })
            {
                try
                {
                    _attachmentStorage.OpenAttachment(attachment);
                }
                catch (Exception ex)
                {
                    ShowValidationError(ex.Message);
                }
            }
        }

        /// <summary>
        /// Removes an attachment from the pending list. Immediately deletes files added during the current session,
        /// while deferring deletion of pre-existing files until the user confirms and saves.
        /// </summary>
        private void RemoveAttachment_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: MaintenanceAttachment attachment })
            {
                _attachments.Remove(attachment);
                if (_newlyImportedInSession.Remove(attachment))
                {
                    _attachmentStorage.DeleteAttachmentFile(attachment);
                }

                RefreshAttachmentsList();
            }
        }

        /// <summary>
        /// Auto-fills title, category, and suggested next due date/odometer when a quick service preset is selected.
        /// </summary>
        private void PresetCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PresetCombo.SelectedIndex < 0)
            {
                return;
            }

            ServicePreset preset = MaintenanceCategories.QuickPresets[PresetCombo.SelectedIndex];
            MaintenanceBox.Text = preset.Title;
            CategoryCombo.SelectedItem = preset.Category;

            DateTimeOffset baseDate = ServiceDatePicker.Date ?? DateTimeOffset.Now;
            if (preset.DefaultIntervalMonths.HasValue)
            {
                NextDueDatePicker.Date = baseDate.AddMonths(preset.DefaultIntervalMonths.Value);
            }

            if (preset.DefaultIntervalMiles.HasValue && !double.IsNaN(MileageBox.Value) && MileageBox.Value >= 0)
            {
                // Convert mile-based preset intervals to rounded 500 km increments when operating in metric mode.
                int interval = _settings.DistanceUnit == DistanceUnit.Miles
                    ? preset.DefaultIntervalMiles.Value
                    : (int)Math.Round(preset.DefaultIntervalMiles.Value * 1.6 / 500.0) * 500;
                NextDueMileageBox.Value = Math.Round(MileageBox.Value) + interval;
            }
        }

        /// <summary>Filters historical shop/provider suggestions as the user types.</summary>
        private void ProviderBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
            {
                string query = sender.Text.Trim();
                sender.ItemsSource = string.IsNullOrWhiteSpace(query)
                    ? _knownProviders
                    : _knownProviders.Where(p => p.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
            }
        }

        /// <summary>Sets <c>NextDueMileageBox</c> to the current odometer value plus the button's distance delta.</summary>
        private void QuickAddDistance_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string raw && int.TryParse(raw, out int delta))
            {
                double baseOdo = !double.IsNaN(MileageBox.Value) && MileageBox.Value >= 0 ? Math.Round(MileageBox.Value) : 0;
                NextDueMileageBox.Value = baseOdo + delta;
            }
        }

        /// <summary>Sets <c>NextDueDatePicker</c> to the selected service date plus the button's month offset.</summary>
        private void QuickAddMonths_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string raw && int.TryParse(raw, out int months))
            {
                DateTimeOffset baseDate = ServiceDatePicker.Date ?? DateTimeOffset.Now;
                NextDueDatePicker.Date = baseDate.AddMonths(months);
            }
        }

        /// <summary>Clears both optional reminder targets (date and odometer).</summary>
        private void ClearReminderButton_Click(object sender, RoutedEventArgs e)
        {
            NextDueDatePicker.Date = null;
            NextDueMileageBox.Value = double.NaN;
        }

        /// <summary>Validates required fields and commits form values to <see cref="ResultRecord"/>.</summary>
        private void ContentDialog_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
            if (!ServiceDatePicker.Date.HasValue)
            {
                ShowValidationError("Please choose a service date.");
                args.Cancel = true;
                return;
            }

            if (double.IsNaN(MileageBox.Value) || MileageBox.Value < 0)
            {
                ShowValidationError("Please enter a valid non-negative odometer reading.");
                args.Cancel = true;
                return;
            }

            string performed = MaintenanceBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(performed))
            {
                ShowValidationError("Please describe the maintenance performed.");
                args.Cancel = true;
                return;
            }

            if (!double.IsNaN(CostBox.Value) && CostBox.Value < 0)
            {
                ShowValidationError("Cost cannot be negative.");
                args.Cancel = true;
                return;
            }

            ValidationInfoBar.IsOpen = false;

            ResultRecord.ServiceDate = ServiceDatePicker.Date.Value;
            ResultRecord.Mileage = (int)Math.Round(MileageBox.Value);
            ResultRecord.Category = CategoryCombo.SelectedItem as string ?? "General";
            ResultRecord.MaintenancePerformed = performed;
            ResultRecord.Cost = double.IsNaN(CostBox.Value) ? null : Math.Round((decimal)CostBox.Value, 2);
            ResultRecord.ServiceProvider = ProviderBox.Text.Trim();
            ResultRecord.PartsUsed = PartsBox.Text.Trim();
            ResultRecord.Notes = NotesBox.Text.Trim();
            ResultRecord.NextDueDate = NextDueDatePicker.Date;
            ResultRecord.NextDueMileage = double.IsNaN(NextDueMileageBox.Value) ? null : (int)Math.Round(NextDueMileageBox.Value);
            ResultRecord.IsReminderDismissed = false;
            ResultRecord.Attachments = _attachments.Select(a => a.Clone()).ToList();
            _saved = true;
        }

        /// <summary>
        /// Cleans up any files imported during this dialog session if the user closed or cancelled without saving.
        /// </summary>
        private void ContentDialog_Closed(ContentDialog sender, ContentDialogClosedEventArgs args)
        {
            if (!_saved && _newlyImportedInSession.Count > 0)
            {
                _attachmentStorage.DeleteAttachmentFiles(_newlyImportedInSession);
                _newlyImportedInSession.Clear();
            }
        }

        /// <summary>Shows an inline error message in the dialog's top <see cref="InfoBar"/>.</summary>
        private void ShowValidationError(string message)
        {
            ValidationInfoBar.Title = "Attention";
            ValidationInfoBar.Message = message;
            ValidationInfoBar.IsOpen = true;
        }
    }
}
