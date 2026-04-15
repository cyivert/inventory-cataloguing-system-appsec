/*
* FILE : FileUploadService.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* Implements secure file upload for item receipt/photo attachments.
*
* Security controls applied:
*   1. Extension whitelist  — only .jpg, .jpeg, .png, .gif, .webp are accepted.
*   2. Magic-byte validation — the first bytes of the file are checked against the
*      known signatures of the declared format to prevent extension-spoofing attacks.
*   3. Size limit           — files larger than MAX_UPLOAD_SIZE_BYTES are rejected.
*   4. GUID filenames       — uploaded files are stored with a random GUID filename,
*      preventing path traversal and filename-based attacks.
*   5. No executable directory — files are stored under wwwroot/uploads/items which
*      the web server serves as static content, not as executable code.
*/

using inventory_cataloguing_system.Constants;
using inventory_cataloguing_system.Services.Interfaces;

namespace inventory_cataloguing_system.Services
{
    //
    // CLASS : FileUploadService
    // DESCRIPTION : Validates and stores uploaded receipt / photo files for items.
    //
    public class FileUploadService : IFileUploadService
    {
        private readonly ILogger<FileUploadService> logger;

        // ── Magic byte signatures for each allowed image format ────────────────
        // These are checked against the first bytes of the uploaded file to confirm
        // the actual content type matches the declared extension.
        private static readonly byte[] MAGIC_JPEG = { 0xFF, 0xD8, 0xFF };
        private static readonly byte[] MAGIC_PNG = { 0x89, 0x50, 0x4E, 0x47 };   // 89PNG
        private static readonly byte[] MAGIC_GIF = { 0x47, 0x49, 0x46, 0x38 };   // GIF8
        private static readonly byte[] MAGIC_RIFF = { 0x52, 0x49, 0x46, 0x46 };  // RIFF (WebP container)
        private static readonly byte[] MAGIC_WEBP = { 0x57, 0x45, 0x42, 0x50 };  // WEBP (at offset 8)

        //
        // FUNCTION : FileUploadService()
        // DESCRIPTION : Injects the logger via DI.
        // PARAMETERS :
        //   ILogger<FileUploadService> logger - structured logger
        // RETURNS : n/a
        //
        public FileUploadService(ILogger<FileUploadService> logger)
        {
            this.logger = logger;
            return;
        }

        //
        // FUNCTION : isValidFileType
        // DESCRIPTION : Validates the uploaded file by checking its extension against the whitelist
        //               AND reading its first bytes to confirm the content matches the declared format.
        //               Both checks must pass — a mismatch indicates likely spoofing.
        // PARAMETERS :
        //   IFormFile file - the uploaded file from the multipart form
        // RETURNS :
        //   bool - true if extension + magic bytes are consistent and allowed, false otherwise
        //
        public bool isValidFileType(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return false;
            }

            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            // Check extension against whitelist
            if (!AppConstants.ALLOWED_IMAGE_EXTENSIONS.Contains(extension))
            {
                return false;
            }

            // Read the first 12 bytes for magic-byte comparison
            byte[] header = new byte[12];
            using Stream stream = file.OpenReadStream();
            int bytesRead = stream.Read(header, 0, header.Length);

            if (bytesRead < 3)
            {
                return false;
            }

            bool magicValid = false;

            switch (extension)
            {
                case ".jpg":
                case ".jpeg":
                    magicValid = startsWith(header, MAGIC_JPEG);
                    break;

                case ".png":
                    magicValid = bytesRead >= 4 && startsWith(header, MAGIC_PNG);
                    break;

                case ".gif":
                    magicValid = bytesRead >= 4 && startsWith(header, MAGIC_GIF);
                    break;

                case ".webp":
                    // WebP: bytes 0-3 == RIFF, bytes 8-11 == WEBP
                    magicValid = bytesRead >= 12
                        && startsWith(header, MAGIC_RIFF)
                        && header[8] == MAGIC_WEBP[0]
                        && header[9] == MAGIC_WEBP[1]
                        && header[10] == MAGIC_WEBP[2]
                        && header[11] == MAGIC_WEBP[3];
                    break;

                default:
                    magicValid = false;
                    break;
            }

            return magicValid;
        }

        //
        // FUNCTION : uploadItemReceipt
        // DESCRIPTION : Validates and saves an item receipt/photo to wwwroot/uploads/items/.
        // PARAMETERS :
        //   IFormFile file                  - the uploaded file
        //   IWebHostEnvironment environment - provides the wwwroot physical path
        // RETURNS :
        //   string? - web-relative path (e.g. "/uploads/items/a1b2c3.jpg") on success, null on failure
        //
        public async Task<string?> uploadItemReceipt(IFormFile file, IWebHostEnvironment environment)
        {
            return await uploadToDir(file, AppConstants.UPLOAD_DIR_ITEMS, environment);
        }

        //
        // FUNCTION : uploadProfilePicture
        // DESCRIPTION : Validates and saves a profile picture to wwwroot/uploads/avatars/.
        //               Applies the same security controls as uploadItemReceipt.
        // PARAMETERS :
        //   IFormFile file                  - the uploaded file
        //   IWebHostEnvironment environment - provides the wwwroot physical path
        // RETURNS :
        //   string? - web-relative path (e.g. "/uploads/avatars/guid.jpg") on success, null on failure
        //
        public async Task<string?> uploadProfilePicture(IFormFile file, IWebHostEnvironment environment)
        {
            return await uploadToDir(file, AppConstants.UPLOAD_DIR_AVATARS, environment);
        }

        //
        // FUNCTION : deleteFile
        // DESCRIPTION : Removes a previously uploaded file from disk using its web-relative path.
        //               Path is canonicalised and verified to stay inside wwwroot before deletion.
        // PARAMETERS :
        //   string webRelativePath          - e.g. "/uploads/items/guid.jpg"
        //   IWebHostEnvironment environment - provides the wwwroot physical path
        // RETURNS :
        //   bool - true if the file was deleted, false if it didn't exist or deletion failed
        //
        public bool deleteFile(string webRelativePath, IWebHostEnvironment environment)
        {
            bool success = false;

            try
            {
                // Canonicalise to absolute path, then verify it stays inside wwwroot.
                // Without this, a crafted path containing ../ sequences could escape wwwroot
                // and delete arbitrary files on the server (path-traversal defence-in-depth).
                string relativePart = webRelativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
                string physicalPath = Path.GetFullPath(Path.Combine(environment.WebRootPath, relativePart));
                string webRoot = Path.GetFullPath(environment.WebRootPath);

                if (!physicalPath.StartsWith(webRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                {
                    logger.LogWarning(
                        "Delete rejected — resolved path escapes wwwroot: '{Path}'", webRelativePath);
                    return false;
                }

                if (File.Exists(physicalPath))
                {
                    File.Delete(physicalPath);
                    logger.LogInformation("Deleted uploaded file — Path:{Path}", webRelativePath);
                    success = true;
                }
                else
                {
                    logger.LogWarning("Delete skipped — file not found at Path:{Path}", webRelativePath);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deleting file at Path:{Path}", webRelativePath);
            }

            return success;
        }

        // ── Private helpers ────────────────────────────────────────────────────

        //
        // FUNCTION : uploadToDir
        // DESCRIPTION : Core upload logic shared by uploadItemReceipt and uploadProfilePicture.
        //               Validates size and file type, then writes a GUID-named file to uploadDir.
        // PARAMETERS :
        //   IFormFile file                  - the uploaded file
        //   string uploadDir                - URL-relative target directory (e.g. "uploads/items")
        //   IWebHostEnvironment environment - provides the wwwroot physical path
        // RETURNS :
        //   string? - web-relative path on success, null on failure
        //
        private async Task<string?> uploadToDir(IFormFile file, string uploadDir, IWebHostEnvironment environment)
        {
            string? webRelativePath = null;

            try
            {
                // ── Size check ──────────────────────────────────────────────────────
                if (file.Length > AppConstants.MAX_UPLOAD_SIZE_BYTES)
                {
                    logger.LogWarning(
                        "Upload rejected — file too large ({Size} bytes, max {Max}) for dir '{Dir}'",
                        file.Length, AppConstants.MAX_UPLOAD_SIZE_BYTES, uploadDir);
                    return null;
                }

                // ── Type validation (extension + magic bytes) ───────────────────────
                if (!isValidFileType(file))
                {
                    logger.LogWarning(
                        "Upload rejected — invalid file type for '{FileName}' to dir '{Dir}'",
                        file.FileName, uploadDir);
                    return null;
                }

                string extension = Path.GetExtension(file.FileName).ToLowerInvariant();

                // ── Build a safe, unpredictable file name ───────────────────────────
                string safeFileName = $"{Guid.NewGuid():N}{extension}";

                string uploadFolder = Path.Combine(
                    environment.WebRootPath,
                    uploadDir.Replace('/', Path.DirectorySeparatorChar));

                Directory.CreateDirectory(uploadFolder);

                string physicalPath = Path.Combine(uploadFolder, safeFileName);

                // ── Write file ──────────────────────────────────────────────────────
                using (FileStream stream = new FileStream(physicalPath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                // Return the URL-safe relative path (forward slashes)
                webRelativePath = $"/{uploadDir}/{safeFileName}";

                logger.LogInformation(
                    "File uploaded — Dir:{Dir} Path:{Path} Size:{Size}",
                    uploadDir, webRelativePath, file.Length);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error uploading '{FileName}' to dir '{Dir}'", file.FileName, uploadDir);
            }

            return webRelativePath;
        }

        //
        // FUNCTION : startsWith
        // DESCRIPTION : Returns true if the header array starts with all bytes in signature.
        // PARAMETERS :
        //   byte[] header    - bytes read from the start of the file
        //   byte[] signature - the expected magic byte sequence
        // RETURNS : bool
        //
        private static bool startsWith(byte[] header, byte[] signature)
        {
            if (header.Length < signature.Length)
            {
                return false;
            }

            for (int i = 0; i < signature.Length; i++)
            {
                if (header[i] != signature[i])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
