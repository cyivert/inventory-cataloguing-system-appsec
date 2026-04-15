/*
* FILE : IFileUploadService.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* Interface for the file upload service. Defines secure upload and deletion operations for
* item receipt/photo attachments.
*/

namespace inventory_cataloguing_system.Services.Interfaces
{
    //
    // INTERFACE : IFileUploadService
    // DESCRIPTION : Contract for secure file upload operations.
    //               All uploaded files are validated by extension whitelist AND magic-byte signature
    //               to prevent extension-spoofing attacks (e.g. a PHP script renamed to .jpg).
    //
    public interface IFileUploadService
    {
        // METHOD : uploadItemReceipt
        // DESCRIPTION : Validates and saves an uploaded file to the item receipt directory.
        //               Returns the web-relative path (e.g. "/uploads/items/guid.jpg") on success, or null on failure.
        Task<string?> uploadItemReceipt(IFormFile file, IWebHostEnvironment environment);

        // METHOD : deleteFile
        // DESCRIPTION : Deletes a previously uploaded file given its web-relative path.
        //               Returns true on success, false if the file was not found or could not be deleted.
        bool deleteFile(string webRelativePath, IWebHostEnvironment environment);

        // METHOD : isValidFileType
        // DESCRIPTION : Checks that the file has an allowed extension AND that its magic bytes match
        //               the declared type. Returns false for any mismatch.
        bool isValidFileType(IFormFile file);

        // METHOD : uploadProfilePicture
        // DESCRIPTION : Validates and saves a profile picture to wwwroot/uploads/avatars/.
        //               Applies the same extension-whitelist + magic-byte security controls as uploadItemReceipt.
        //               Returns the web-relative path on success, or null on failure.
        Task<string?> uploadProfilePicture(IFormFile file, IWebHostEnvironment environment);
    }
}
