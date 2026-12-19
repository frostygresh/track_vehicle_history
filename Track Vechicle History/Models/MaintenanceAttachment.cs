using System;
using System.IO;
using System.Text.Json.Serialization;

namespace Track_Vechicle_History.Models
{
    /// <summary>
    /// Metadata for a document or photo attached to a <see cref="VehicleMaintenanceRecord"/>.
    /// The underlying file is copied into the app's managed local <c>Attachments</c> directory.
    /// </summary>
    public class MaintenanceAttachment
    {
        /// <summary>Gets or sets the unique identifier for this attachment entry.</summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>Gets or sets the original display filename as selected by the user.</summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the collision-safe filename stored inside the local <c>Attachments</c> directory.</summary>
        public string StoredFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the lowercase file extension (including leading dot, e.g., <c>".pdf"</c>).</summary>
        public string FileExtension { get; set; } = string.Empty;

        /// <summary>Gets or sets the attachment size in bytes captured at import time.</summary>
        public long FileSizeBytes { get; set; }

        /// <summary>Gets or sets the timestamp when the document was attached.</summary>
        public DateTimeOffset AddedAt { get; set; } = DateTimeOffset.Now;

        /// <summary>
        /// Gets a human-readable size string scaled to bytes (B), kilobytes (KB), or megabytes (MB).
        /// </summary>
        [JsonIgnore]
        public string FileSizeDisplay
        {
            get
            {
                if (FileSizeBytes < 1024)
                {
                    return $"{FileSizeBytes} B";
                }

                if (FileSizeBytes < 1024 * 1024)
                {
                    return $"{FileSizeBytes / 1024.0:F1} KB";
                }

                return $"{FileSizeBytes / (1024.0 * 1024.0):F2} MB";
            }
        }

        /// <summary>
        /// Gets the lowercase extension, falling back to parsing <see cref="FileName"/> if <see cref="FileExtension"/> is empty.
        /// </summary>
        [JsonIgnore]
        public string NormalizedExtension
        {
            get
            {
                string ext = !string.IsNullOrWhiteSpace(FileExtension)
                    ? FileExtension
                    : Path.GetExtension(FileName);
                return ext.ToLowerInvariant();
            }
        }

        /// <summary>
        /// Gets the Segoe Fluent Icons glyph matching the attachment's file type (PDF, image, spreadsheet, document, or generic clip).
        /// </summary>
        [JsonIgnore]
        public string Glyph => NormalizedExtension switch
        {
            ".pdf" => "\uEA90",
            ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" or ".webp" or ".heic" or ".tif" or ".tiff" => "\uEB9F",
            ".xls" or ".xlsx" or ".csv" => "\uE9F9",
            ".doc" or ".docx" or ".rtf" or ".txt" or ".md" => "\uE8A5",
            _ => "\uE723"
        };

        /// <summary>
        /// Gets the accent hex color used to visually differentiate file types in chips and dialog rows.
        /// </summary>
        [JsonIgnore]
        public string AccentHex => NormalizedExtension switch
        {
            ".pdf" => "#DC2626",
            ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" or ".webp" or ".heic" or ".tif" or ".tiff" => "#0284C7",
            ".xls" or ".xlsx" or ".csv" => "#059669",
            ".doc" or ".docx" or ".rtf" or ".txt" or ".md" => "#4F46E5",
            _ => "#64748B"
        };

        /// <summary>
        /// Creates a shallow copy of this attachment metadata so dialog edits can be cancelled safely.
        /// </summary>
        /// <returns>A new <see cref="MaintenanceAttachment"/> instance with identical metadata.</returns>
        public MaintenanceAttachment Clone()
        {
            return new MaintenanceAttachment
            {
                Id = Id,
                FileName = FileName,
                StoredFileName = StoredFileName,
                FileExtension = FileExtension,
                FileSizeBytes = FileSizeBytes,
                AddedAt = AddedAt
            };
        }
    }
}
