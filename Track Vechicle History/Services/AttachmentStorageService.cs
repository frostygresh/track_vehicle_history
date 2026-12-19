using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Track_Vechicle_History.Models;

namespace Track_Vechicle_History.Services
{
    /// <summary>
    /// Manages local file storage for documents and photos attached to maintenance records.
    /// Copies imported files into a dedicated managed folder using collision-safe names so records
    /// stay intact even if the user moves or deletes the original source file.
    /// </summary>
    public class AttachmentStorageService
    {
        private readonly string _attachmentsDirectory;

        /// <summary>
        /// Initializes a new instance of <see cref="AttachmentStorageService"/>.
        /// </summary>
        /// <param name="attachmentsDirectory">
        /// Optional directory override (primarily for isolated testing); defaults to <see cref="AppStoragePaths.AttachmentsDirectory"/>.
        /// </param>
        public AttachmentStorageService(string? attachmentsDirectory = null)
        {
            _attachmentsDirectory = string.IsNullOrWhiteSpace(attachmentsDirectory)
                ? AppStoragePaths.AttachmentsDirectory
                : attachmentsDirectory;
        }

        /// <summary>
        /// Gets the managed attachments folder path, ensuring the directory exists on disk.
        /// </summary>
        public string AttachmentsDirectory
        {
            get
            {
                Directory.CreateDirectory(_attachmentsDirectory);
                return _attachmentsDirectory;
            }
        }

        /// <summary>
        /// Copies an external file into the managed attachments directory and builds its metadata record.
        /// </summary>
        /// <param name="sourceFilePath">Full path to the source document selected or dropped by the user.</param>
        /// <returns>A populated <see cref="MaintenanceAttachment"/> referencing the stored copy.</returns>
        /// <exception cref="FileNotFoundException">Thrown if <paramref name="sourceFilePath"/> does not exist.</exception>
        public async Task<MaintenanceAttachment> ImportFileAsync(string sourceFilePath)
        {
            if (string.IsNullOrWhiteSpace(sourceFilePath) || !File.Exists(sourceFilePath))
            {
                throw new FileNotFoundException("The selected document could not be found.", sourceFilePath);
            }

            Directory.CreateDirectory(_attachmentsDirectory);

            var info = new FileInfo(sourceFilePath);
            Guid id = Guid.NewGuid();
            string originalName = info.Name;
            string extension = info.Extension;

            // Prefix with a unique GUID while retaining a short sanitized basename for readability on disk.
            string safeBase = SanitizeName(Path.GetFileNameWithoutExtension(originalName));
            if (safeBase.Length > 40)
            {
                safeBase = safeBase[..40];
            }

            string storedFileName = string.IsNullOrWhiteSpace(safeBase)
                ? $"{id:N}{extension}"
                : $"{id:N}_{safeBase}{extension}";

            string destinationPath = Path.Combine(_attachmentsDirectory, storedFileName);

            // Open with ReadWrite sharing so files currently previewed in another app can still be attached.
            await using (FileStream source = new(sourceFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            await using (FileStream dest = new(destinationPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await source.CopyToAsync(dest);
            }

            return new MaintenanceAttachment
            {
                Id = id,
                FileName = originalName,
                StoredFileName = storedFileName,
                FileExtension = extension.ToLowerInvariant(),
                FileSizeBytes = info.Length,
                AddedAt = DateTimeOffset.Now
            };
        }

        /// <summary>
        /// Computes the absolute filesystem path for a stored attachment.
        /// </summary>
        /// <param name="attachment">The attachment metadata entry.</param>
        /// <returns>The full path inside the managed attachments directory.</returns>
        public string GetFullPath(MaintenanceAttachment attachment)
        {
            return Path.Combine(_attachmentsDirectory, attachment.StoredFileName);
        }

        /// <summary>
        /// Checks whether the backing file for an attachment currently exists on disk.
        /// </summary>
        /// <param name="attachment">The attachment metadata entry to verify.</param>
        /// <returns><c>true</c> if the stored file exists; otherwise <c>false</c>.</returns>
        public bool Exists(MaintenanceAttachment attachment)
        {
            if (string.IsNullOrWhiteSpace(attachment.StoredFileName))
            {
                return false;
            }

            return File.Exists(GetFullPath(attachment));
        }

        /// <summary>
        /// Opens the attached document in the operating system's default viewer via shell execute.
        /// </summary>
        /// <param name="attachment">The attachment to launch.</param>
        /// <exception cref="FileNotFoundException">Thrown if the stored file is missing.</exception>
        public void OpenAttachment(MaintenanceAttachment attachment)
        {
            string fullPath = GetFullPath(attachment);
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException($"Attached file \"{attachment.FileName}\" is missing from local storage.", fullPath);
            }

            Process.Start(new ProcessStartInfo(fullPath) { UseShellExecute = true });
        }

        /// <summary>
        /// Opens Windows File Explorer with the stored attachment file highlighted.
        /// </summary>
        /// <param name="attachment">The attachment to reveal.</param>
        /// <exception cref="FileNotFoundException">Thrown if the stored file is missing.</exception>
        public void RevealInExplorer(MaintenanceAttachment attachment)
        {
            string fullPath = GetFullPath(attachment);
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException($"Attached file \"{attachment.FileName}\" is missing from local storage.", fullPath);
            }

            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{fullPath}\"") { UseShellExecute = true });
        }

        /// <summary>
        /// Copies a stored attachment out to a user-selected destination path.
        /// </summary>
        /// <param name="attachment">The attachment to export.</param>
        /// <param name="destinationPath">The target file path chosen by the user.</param>
        /// <exception cref="FileNotFoundException">Thrown if the stored file is missing.</exception>
        public async Task SaveCopyAsAsync(MaintenanceAttachment attachment, string destinationPath)
        {
            string fullPath = GetFullPath(attachment);
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException($"Attached file \"{attachment.FileName}\" is missing from local storage.", fullPath);
            }

            string? dir = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                Directory.CreateDirectory(dir);
            }

            await using FileStream source = new(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            await using FileStream dest = new(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None);
            await source.CopyToAsync(dest);
        }

        /// <summary>
        /// Deletes the backing file for a single attachment using best-effort error handling.
        /// </summary>
        /// <param name="attachment">The attachment whose stored file should be deleted.</param>
        public void DeleteAttachmentFile(MaintenanceAttachment attachment)
        {
            if (string.IsNullOrWhiteSpace(attachment.StoredFileName))
            {
                return;
            }

            try
            {
                string fullPath = GetFullPath(attachment);
                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }
            }
            catch
            {
                // Best-effort cleanup: ignore lock errors if the file is currently open in an external viewer.
            }
        }

        /// <summary>
        /// Deletes the backing files for a collection of attachments.
        /// </summary>
        /// <param name="attachments">The attachments whose files should be removed from disk.</param>
        public void DeleteAttachmentFiles(IEnumerable<MaintenanceAttachment> attachments)
        {
            foreach (MaintenanceAttachment attachment in attachments)
            {
                DeleteAttachmentFile(attachment);
            }
        }

        /// <summary>
        /// Computes total file count and cumulative disk usage across the managed attachments folder.
        /// </summary>
        /// <returns>A tuple containing the number of stored files and their combined size in bytes.</returns>
        public (int Count, long TotalBytes) GetStorageStats()
        {
            if (!Directory.Exists(_attachmentsDirectory))
            {
                return (0, 0);
            }

            int count = 0;
            long totalBytes = 0;
            foreach (string file in Directory.EnumerateFiles(_attachmentsDirectory))
            {
                try
                {
                    var fi = new FileInfo(file);
                    count++;
                    totalBytes += fi.Length;
                }
                catch
                {
                    // Skip transient or inaccessible filesystem entries.
                }
            }

            return (count, totalBytes);
        }

        /// <summary>
        /// Strips invalid path characters and replaces spaces with underscores to create safe storage filenames.
        /// </summary>
        /// <param name="raw">The raw filename without extension.</param>
        /// <returns>A filesystem-safe filename segment.</returns>
        private static string SanitizeName(string raw)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            string cleaned = string.Join("_", raw.Split(invalid, StringSplitOptions.RemoveEmptyEntries)).Trim();
            return cleaned.Replace(' ', '_');
        }
    }
}
