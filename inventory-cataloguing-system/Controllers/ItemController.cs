/*
* FILE : ItemController.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This controller handles all CRUD operations and searching for Items.  All data is scoped to the authenticated user via the service layer.
*/

using inventory_cataloguing_system.Constants;
using inventory_cataloguing_system.Database;
using inventory_cataloguing_system.Models;
using inventory_cataloguing_system.Models.ViewModels;
using inventory_cataloguing_system.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace inventory_cataloguing_system.Controllers
{
    //
    // CLASS : ItemController()
    //  DESCRIPTION : CRUD and search for Items. All data is scope to the authenticated user via the service layer
    //
    [Authorize]
    public class ItemController : Controller
    {
        private readonly IItemService itemService;
        private readonly IFileUploadService fileUploadService;
        private readonly IWebHostEnvironment environment;
        private readonly ApplicationDbContext dbContext;
        private readonly ILogger<ItemController> logger;

        //
        // FUNCTION : ItemController()
        // DESCRIPTION : Injects dependencies via DI. We need the item service for all operations, the DB context to load categories for dropdowns, and a logger for structured logging of errors and warnings.
        // PARAMETERS : 
        // IItemService itemService - item business logic
        // ApplicationDbContext dbContext - needed to load category dropdown
        // ILogger<ItemController> logger - structured logger
        // RETURNS : n/a
        //
        public ItemController(IItemService itemService, IFileUploadService fileUploadService,
            IWebHostEnvironment environment, ApplicationDbContext dbContext, ILogger<ItemController> logger)
        {
            this.itemService = itemService;
            this.fileUploadService = fileUploadService;
            this.environment = environment;
            this.dbContext = dbContext;
            this.logger = logger;
            return;
        }

        //
        // FUNCTION : getCurrentUserId()
        // DESCRIPTION : Reads the UserId claim from the authenticated user's cookie.
        // PARAMETERS : n/a
        // RETURNS :
        // return userId - Authenticated user's ID, or 0 if claim is missing or invalid. This is used to scope all item operations to the current user.
        //
        private int getCurrentUserId()
        {
            int userId = 0;
            System.Security.Claims.Claim? claim = User.FindFirst(AppConstants.CLAIM_USER_ID);
            if (claim != null && int.TryParse(claim.Value, out int parsed))
            {
                userId = parsed;
            }
            return userId;
        }

        //
        // FUNCTION : buildCategorySelectList()
        // DESCRIPTION : Loads all categories from the database and returns a SelectListItem list for use in a dropdown,
        //               with a blank "-- Select Category --" option at the top.
        // PARAMETERS : n/a
        // RETURNS :
        // return selectItems - List<SelectListItem> containing all categories ordered by name, with a blank default option
        //
        private async Task<List<SelectListItem>> buildCategorySelectList()
        {
            // load categories from DB, ordered by name for better UX
            List<Category> categories = await dbContext.Categories.OrderBy(c => c.Name).ToListAsync();

            // start with a default blank option
            List<SelectListItem> selectItems = new List<SelectListItem>
            {
                new SelectListItem { Value = "", Text = "-- Select Category --" }
            };

            // add each category as an option
            foreach (Category category in categories)
            {
                selectItems.Add(new SelectListItem
                {
                    Value = category.CategoryId.ToString(),
                    Text = category.Name
                });
            }

            return selectItems;
        }

        //
        // FUNCTION : buildConditionSelectList()
        // DESCRIPTION : Returns the hardcoded condition options as a SelectListItem list.
        //               Values match the constraint on the Condition column.
        // PARAMETERS : n/a
        // RETURNS :
        // return conditions - List<SelectListItem> - Condition options for a <select> element, with a blank "-- Select Condition --" option at the top.
        //
        private List<SelectListItem> buildConditionSelectList()
        {
            List<SelectListItem> conditions = new List<SelectListItem>
            {
                new SelectListItem { Value = "", Text = "-- Select Condition --" },
                new SelectListItem { Value = AppConstants.CONDITION_NEW,  Text = "New"  },
                new SelectListItem { Value = AppConstants.CONDITION_GOOD, Text = "Good" },
                new SelectListItem { Value = AppConstants.CONDITION_FAIR, Text = "Fair" },
                new SelectListItem { Value = AppConstants.CONDITION_POOR, Text = "Poor" }
            };
            return conditions;
        }

        //
        // FUNCTION : Index()
        // DESCRIPTION : List all non-deleted items in a room.
        // PARAMETERS : 
        // int roomId - PK of the parent room, used to scope the item query
        // int residenceId - Passed through for breadcrumb / back-link, not used for data loading but needed for the view
        // RETURNS :
        // return result - View with item list, or 403.
        public async Task<IActionResult> Index(int roomId, int residenceId)
        {
            IActionResult result;

            try
            {
                int userId = getCurrentUserId();
                List<Item> items = await itemService.getItemsByRoom(roomId, userId);
                ViewBag.RoomId = roomId;
                ViewBag.ResidenceId = residenceId;
                result = View(items);
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Error loading items for RoomId:{RoomId}", roomId);
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR);
            }

            return result;
        }

        //
        // FUNCTION : Search()
        // DESCRIPTION : GET - displays the search form and, if parameters are present, shows matching items scoped to the authenticated user's residences. Search is case-insensitive partial match on ItemName and Brand.
        // PARAMETERS : 
        // string? query - Text to match against ItemName / Brand
        // int? categoryId - Optional category filter
        // string? condition - Optional condition filter
        // RETURNS :
        // return result - Search view with results, or 500 on error. If no search parameters are provided, an empty form is shown without results.
        //
        [HttpGet]
        public async Task<IActionResult> Search(string? query, int? categoryId, string? condition)
        {
            IActionResult result;

            try
            {
                int userId = getCurrentUserId();

                ItemSearchViewModel viewModel = new ItemSearchViewModel
                {
                    SearchQuery = query,
                    CategoryId = categoryId,
                    Condition = condition,
                    CategoryList = await buildCategorySelectList(),
                    ConditionList = buildConditionSelectList()
                };

                // Only run the query if at least one filter is provided
                bool hasFilter = !string.IsNullOrWhiteSpace(query)
                    || categoryId.HasValue
                    || !string.IsNullOrWhiteSpace(condition);

                if (hasFilter)
                {
                    viewModel.Results = await itemService.searchItems(
                        userId, query, categoryId, condition);
                }

                result = View(viewModel);
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Error during item search for UserId:{UserId}", getCurrentUserId());
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR);
            }

            return result;
        }

        //
        // FUNCTION : Create()
        // DESCRIPTION : GET - displays blank item creation form with dropdown populated
        // PARAMETERS : 
        // int roomId - PK of the parent room, used to associate the new item with the correct room
        // int residenceId - Passed through for redirect after save, not used for data loading but needed for the view
        // RETURNS :
        // return reuslt - IActionResult - Create view with empty form, or 500 on error
        //
        [HttpGet]
        public async Task<IActionResult> Create(int roomId, int residenceId)
        {
            IActionResult result;

            try
            {
                ItemFormViewModel viewModel = new ItemFormViewModel
                {
                    RoomId = roomId,
                    ResidenceId = residenceId,
                    CategoryList = await buildCategorySelectList(),
                    ConditionList = buildConditionSelectList()
                };
                result = View(viewModel);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading item create form for RoomId:{RoomId}", roomId);
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR);
            }

            return result;
        }

        //
        // FUNCTION : Create()
        // DESCRIPTION : POST - saves a new item to the specified room.
        // PARAMETERS : 
        // ItemFormViewModel model - Bound and validated form data from the create item form. Contains all necessary fields to create an item, as well as the RoomId and ResidenceId for association and redirect.
        // RETURNS :
        // return result - IActionResult - Redirect to Residence Details on a success, same view on failure   
        //
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ItemFormViewModel model)
        {
            IActionResult result;

            try
            {
                if (!ModelState.IsValid)
                {
                    // Repopulate dropdowns before returning the form
                    model.CategoryList = await buildCategorySelectList();
                    model.ConditionList = buildConditionSelectList();
                    result = View(model);
                }
                else
                {
                    int userId = getCurrentUserId();
                    Item newItem = await itemService.createItem(model, userId);
                    TempData["SuccessMessage"] = "Item added successfully.";
                    result = RedirectToAction("Details", "Residence",
                        new { id = model.ResidenceId });
                }
            }
            catch (UnauthorizedAccessException)
            {
                result = StatusCode(AppConstants.HTTP_FORBIDDEN);
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Error creating item in RoomId:{RoomId}", model.RoomId);
                model.CategoryList = await buildCategorySelectList();
                model.ConditionList = buildConditionSelectList();
                ModelState.AddModelError(string.Empty, "Failed to save item. Please try again.");
                result = View(model);
            }

            return result;
        }

        //
        // FUNCTION : Edit()
        // DESCRIPTION : GET - loads an item for editing with dropdowns populated
        // PARAMETERS : 
        // int id - PK of the item to edit, passed via route
        // RETURNS :
        // return result - IActionResult - Edit view with form populated, or 403 if the item doesn't belong to the user, or 500 on error
        //
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            IActionResult result;

            try
            {
                int userId = getCurrentUserId();
                Item? item = await itemService.getItemById(id, userId);

                if (item == null)
                {
                    logger.LogWarning("Edit denied — ItemId:{ItemId} UserId:{UserId}", id, userId);
                    result = StatusCode(AppConstants.HTTP_FORBIDDEN);
                }
                else
                {
                    // Determine residenceId for redirect after save
                    int residenceId = item.Room?.ResidenceId ?? 0;

                    ItemFormViewModel viewModel = new ItemFormViewModel
                    {
                        ItemId = item.ItemId,
                        RoomId = item.RoomId,
                        ResidenceId = residenceId,
                        ItemName = item.ItemName,
                        Condition = item.Condition,
                        CategoryId = item.CategoryId,
                        Brand = item.Brand,
                        ModelNumber = item.ModelNumber,
                        SerialNumber = item.SerialNumber,
                        PurchaseDate = item.PurchaseDate,
                        PurchasePrice = item.PurchasePrice,
                        EstimatedValue = item.EstimatedValue,
                        Description = item.Description,
                        CategoryList = await buildCategorySelectList(),
                        ConditionList = buildConditionSelectList()
                    };

                    result = View(viewModel);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading edit for ItemId:{ItemId}", id);
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR);
            }

            return result;
        }

        //
        // FUNCTION : Edit()
        // DESCRIPTION : POST — applies validated changes to an existing item. to the ItemFormViewModel.
        // PARAMETERS :
        // int id - Route PK of the item being edited, used to identify which item to update and for authorization checks
        // ItemFormViewModel model - Updated form data from the edit item form. Contains all editable fields, as well as the ResidenceId for redirect after save.
        // RETURNS :
        // return result - IActionResult - Redirect to Residence Details on success, 403 if the item doesn't belong to the user, or same view with error on validation failure
        //
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ItemFormViewModel model)
        {
            IActionResult result;

            try
            {
                model.ItemId = id;

                if (!ModelState.IsValid)
                {
                    model.CategoryList = await buildCategorySelectList();
                    model.ConditionList = buildConditionSelectList();
                    result = View(model);
                }
                else
                {
                    int userId = getCurrentUserId();
                    bool success = await itemService.updateItem(model, userId);

                    if (success)
                    {
                        TempData["SuccessMessage"] = "Item updated successfully.";
                        result = RedirectToAction("Details", "Residence",
                            new { id = model.ResidenceId });
                    }
                    else
                    {
                        logger.LogWarning(
                            "Edit POST denied — ItemId:{ItemId} UserId:{UserId}", id, userId);
                        result = StatusCode(AppConstants.HTTP_FORBIDDEN);
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error updating ItemId:{ItemId}", id);
                model.CategoryList = await buildCategorySelectList();
                model.ConditionList = buildConditionSelectList();
                ModelState.AddModelError(string.Empty, "Failed to update item. Please try again.");
                result = View(model);
            }

            return result;
        }

        //
        // FUNCTION : Delete()
        // DESCRIPTION : POST - soft-deletes an item. Item is kept in database but hidden from views
        // PARAMETERS : 
        // int id - PK of the item to soft-delete, passed via route
        // int residenceId - Used for redirect back to the residence details after deletion, passed via route
        // RETURNS :
        // return result - IActionResult - Redirect to Residence Details on success, 403 if the item doesn't belong to the user, or 500 on error
        //
        //
        // FUNCTION : UploadReceipt()
        // DESCRIPTION : GET — displays the file upload form for an item receipt or photo.
        //               The item must belong to the authenticated user.
        // PARAMETERS :
        //   int id          - PK of the item to upload a receipt for
        //   int residenceId - passed through for breadcrumb / redirect after upload
        // RETURNS :
        //   IActionResult - Upload view, or 403 if item not owned by user, or 500 on error
        //
        [HttpGet]
        public async Task<IActionResult> UploadReceipt(int id, int residenceId)
        {
            IActionResult result;

            try
            {
                int userId = getCurrentUserId();
                Item? item = await itemService.getItemById(id, userId);

                if (item == null)
                {
                    logger.LogWarning("UploadReceipt GET denied — ItemId:{ItemId} UserId:{UserId}", id, userId);
                    result = StatusCode(AppConstants.HTTP_FORBIDDEN);
                }
                else
                {
                    ViewBag.ItemId = id;
                    ViewBag.ItemName = item.ItemName;
                    ViewBag.ResidenceId = residenceId;
                    ViewBag.ExistingPath = item.ReceiptImagePath;
                    ViewBag.MaxUploadMb = AppConstants.MAX_UPLOAD_SIZE_MB;
                    ViewBag.AllowedExtensions = string.Join(", ", AppConstants.ALLOWED_IMAGE_EXTENSIONS);
                    result = View();
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading UploadReceipt form for ItemId:{ItemId}", id);
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR);
            }

            return result;
        }

        //
        // FUNCTION : UploadReceipt()
        // DESCRIPTION : POST — validates and saves an uploaded receipt or photo for an item.
        //               Security controls: extension whitelist, magic-byte check, 5 MB size limit, GUID filename.
        //               The item must belong to the authenticated user (enforced at service layer).
        // PARAMETERS :
        //   int id          - PK of the item
        //   int residenceId - for redirect after success
        //   IFormFile file  - the uploaded file from the multipart form
        // RETURNS :
        //   IActionResult - redirect to Residence Details on success, or re-render form on failure
        //
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(AppConstants.MAX_UPLOAD_SIZE_BYTES + 65536)] // extra 64 KB for form overhead
        public async Task<IActionResult> UploadReceipt(int id, int residenceId, IFormFile file)
        {
            IActionResult result;

            try
            {
                int userId = getCurrentUserId();

                // ── Presence check ─────────────────────────────────────────────────
                if (file == null || file.Length == 0)
                {
                    TempData["ErrorMessage"] = "No file selected.";
                    result = RedirectToAction("UploadReceipt", new { id, residenceId });
                    return result;
                }

                // ── Type + magic-byte validation ───────────────────────────────────
                if (!fileUploadService.isValidFileType(file))
                {
                    logger.LogWarning(
                        "Invalid file type upload attempt — ItemId:{ItemId} UserId:{UserId} FileName:{Name}",
                        id, userId, file.FileName);
                    TempData["ErrorMessage"] =
                        $"Invalid file type. Allowed: {string.Join(", ", AppConstants.ALLOWED_IMAGE_EXTENSIONS)}.";
                    result = RedirectToAction("UploadReceipt", new { id, residenceId });
                    return result;
                }

                // ── Size check ─────────────────────────────────────────────────────
                if (file.Length > AppConstants.MAX_UPLOAD_SIZE_BYTES)
                {
                    TempData["ErrorMessage"] = $"File too large. Maximum size is {AppConstants.MAX_UPLOAD_SIZE_MB} MB.";
                    result = RedirectToAction("UploadReceipt", new { id, residenceId });
                    return result;
                }

                // ── Save file (service handles GUID naming + directory creation) ───
                string? webPath = await fileUploadService.uploadItemReceipt(file, environment);

                if (webPath == null)
                {
                    TempData["ErrorMessage"] = "Upload failed. Please try again.";
                    result = RedirectToAction("UploadReceipt", new { id, residenceId });
                    return result;
                }

                // ── Persist path on item (service verifies ownership) ──────────────
                bool saved = await itemService.updateReceiptPath(id, userId, webPath);

                if (saved)
                {
                    TempData["SuccessMessage"] = "Receipt uploaded successfully.";
                    result = RedirectToAction("Details", "Residence", new { id = residenceId });
                }
                else
                {
                    // Ownership check failed — clean up the file we just saved
                    fileUploadService.deleteFile(webPath, environment);
                    result = StatusCode(AppConstants.HTTP_FORBIDDEN);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error during receipt upload for ItemId:{ItemId}", id);
                TempData["ErrorMessage"] = "An unexpected error occurred during upload.";
                result = RedirectToAction("UploadReceipt", new { id, residenceId });
            }

            return result;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, int residenceId)
        {
            IActionResult result;

            try
            {
                int userId = getCurrentUserId();
                bool success = await itemService.softDeleteItem(id, userId);

                if (success)
                {
                    TempData["SuccessMessage"] = "Item removed.";
                    result = RedirectToAction("Details", "Residence", new { id = residenceId });
                }
                else
                {
                    logger.LogWarning(
                        "Delete denied — ItemId:{ItemId} UserId:{UserId}", id, userId);
                    result = StatusCode(AppConstants.HTTP_FORBIDDEN);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deleting ItemId:{ItemId}", id);
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR);
            }

            return result;
        }
    }
}
