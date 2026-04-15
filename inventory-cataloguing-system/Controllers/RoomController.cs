/*
* FILE : RoomController.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* Room controller handles all CRUD operations for Room entities, which are scoped to the authenticated user's residences.
*/

using inventory_cataloguing_system.Constants;
using inventory_cataloguing_system.Models;
using inventory_cataloguing_system.Models.ViewModels;
using inventory_cataloguing_system.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace inventory_cataloguing_system.Controllers
{
    //
    // CLASS : RoomController
    // DESCRIPTION : This controller manages CRUD operations for rooms, scoped to the authenticated user's residences.
    //              All actions verify that the parent residence belongs to the current user before allowing access.
    //
    [Authorize]
    public class RoomController : Controller
    {
        private readonly IRoomService roomService;
        private readonly ILogger<RoomController> logger;


        //
        // FUNCTION : RoomController()
        // DESCRIPTION : Assigns injected dependencies to private fields for use in action methods.
        // PARAMETERS : 
        //  IRoomService roomService - Service layer for room operations, injected by DI container
        //  ILogger<RoomController> logger - Logger for recording errors and important events, injected by DI container
        // RETURNS : n/a
        //
        public RoomController(IRoomService roomService, ILogger<RoomController> logger)
        {
            this.roomService = roomService;
            this.logger = logger;
            return;
        }

        //
        // FUNCTION : getCurrentUserId()
        // DESCRIPTION : Helper method to extract the current user's ID from claims. Returns 0 if not found or invalid.
        // PARAMETERS : n/a
        // RETURNS :
        // return userId - int representing the authenticated user's ID, or 0 if the claim is missing or cannot be parsed
        //
        private int getCurrentUserId()
        {
            int userId = 0;

            // ClaimsPrincipal.FindFirst returns null if the claim is not found, so we check for null before trying to parse.
            System.Security.Claims.Claim? claim = User.FindFirst(AppConstants.CLAIM_USER_ID);

            // TryParse will return false if the claim value is not a valid integer, so we only assign userId if parsing succeeds.
            if (claim != null && int.TryParse(claim.Value, out int parsed))
            {
                userId = parsed;
            }
            return userId;
        }

        //
        // FUNCTION : Index()
        // DESCRIPTION : Loads all rooms for a given residence, but only if the residence belongs to the current user. Returns 403 if not authorized, 500 on error.
        // PARAMETERS : 
        // int residenceId - The parent residence to load rooms for. This is required to ensure we only show rooms for residences owned by the user, and to provide context in the view.
        // RETURNS :
        // returns a view with a list of rooms if successful, 403 Forbidden if the residence does not belong to the user, or 500 Internal Server Error if an exception occurs.
        //
        public async Task<IActionResult> Index(int residenceId)
        {
            IActionResult result;

            // We rely on the service layer to enforce that the residence belongs to the user.
            try
            {
                int userId = getCurrentUserId();
                List<Room> rooms = await roomService.getRoomByResidence(residenceId, userId);

                // If empty and we didn't get an error, the user doesn't own this residence
                ViewBag.ResidenceId = residenceId;
                result = View(rooms);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading rooms for ResidenceId:{ResidenceId}", residenceId);
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR);
            }

            return result;
        }

        //
        // FUNCTION : Create()
        // DESCRIPTION : GET — loads a blank form for creating a new room. Requires residenceId to associate the new room with its parent residence. Returns 403 if the residence does not belong to the user.
        // PARAMETERS : 
        // int residenceId - The parent residence to attach the new room to
        // RETURNS :
        // returns result - a view with an empty RoomFormViewModel if successful, or 403 Forbidden if the residence does not belong to the user.
        //
        [HttpGet]
        public IActionResult Create(int residenceId)
        {
            RoomFormViewModel viewModel = new RoomFormViewModel
            {
                ResidenceId = residenceId
            };
            IActionResult result = View(viewModel);
            return result;
        }

        //
        // FUNCTION : Create()
        // DESCRIPTION : POST — accepts form data to create a new room. Validates that the residence belongs to the user and that the model state is valid.        
        // PARAMETERS : 
        // RoomFormViewModel model - The form data submitted by the user, which includes the
        // RETURNS :
        // returns a redirect to the parent residence details page if successful, or re-displays the form with validation errors if the model state is invalid, or 403 Forbidden if the residence does not belong to the user.
        //
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RoomFormViewModel model)
        {
            IActionResult result;

            try
            {
                // The service layer will check that the residence belongs to the user before allowing creation. If it doesn't, it will throw an UnauthorizedAccessException which we catch and return a 403.
                if (!ModelState.IsValid)
                {
                    result = View(model);
                }
                else
                {
                    int userId = getCurrentUserId();
                    Room newRoom = await roomService.createRoom(model, userId);
                    TempData["SuccessMessage"] = "Room added successfully.";
                    result = RedirectToAction("Details", "Residence", new { id = model.ResidenceId });
                }
            }
            catch (UnauthorizedAccessException)
            {
                result = StatusCode(AppConstants.HTTP_FORBIDDEN);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error creating room in ResidenceId:{ResidenceId}", model.ResidenceId);
                ModelState.AddModelError(string.Empty, "Failed to save the room. Please try again.");
                result = View(model);
            }

            return result;
        }

        //
        // FUNCTION : Edit()
        // DESCRIPTION : GET — loads an existing room's data into a form for editing. Validates that the room belongs to the user. Returns 403 if not authorized, 500 on error.
        // PARAMETERS : 
        // int id - The PK of the room to edit. We will load this room and verify that it belongs to the user before allowing access to the edit form.
        // RETURNS :
        // return result - a view with the room's current data if successful, 403 Forbidden if the room does not belong to the user, or 500 Internal Server Error if an exception occurs.
        //
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            IActionResult result;

            try
            {
                // The service layer will check that the room belongs to the user when we try to load it.
                int userId = getCurrentUserId();
                Room? room = await roomService.getRoomById(id, userId);

                // If the service returns null, it means either the room doesn't exist or it doesn't belong to the user. In either case, we don't want to reveal that information, so we just return a generic 403 Forbidden.
                if (room == null)
                {
                    logger.LogWarning("Edit denied — RoomId:{RoomId} UserId:{UserId}", id, userId);
                    result = StatusCode(AppConstants.HTTP_FORBIDDEN);
                }
                else
                {
                    RoomFormViewModel viewModel = new RoomFormViewModel
                    {
                        RoomId = room.RoomId,
                        ResidenceId = room.ResidenceId,
                        RoomName = room.RoomName,
                        FloorLevel = room.FloorLevel,
                        Notes = room.Notes
                    };
                    result = View(viewModel);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading edit for RoomId:{RoomId}", id);
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR);
            }

            return result;
        }

        //
        // FUNCTION : Edit()
        // DESCRIPTION : POST — accepts form data to update an existing room.
        // PARAMETERS : 
        // int id - The PK of the room being edited. This is used to identify which room to update, and is also included in the RoomFormViewModel for validation.
        // RoomFormViewModel model - The form data submitted by the user, which includes the updated room information. The model's RoomId should match the id parameter for consistency and validation.
        // RETURNS :
        // return result - a redirect to the parent residence details page if successful.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, RoomFormViewModel model)
        {
            IActionResult result;

            try
            {
                model.RoomId = id;

                // the service layer will check that the room belongs to the user when we try to update it. If it doesn't, it will return false and we will return a 403.
                if (!ModelState.IsValid)
                {
                    result = View(model);
                }
                else
                {
                    int userId = getCurrentUserId();
                    bool success = await roomService.updateRoom(model, userId);

                    if (success)
                    {
                        TempData["SuccessMessage"] = "Room updated successfully.";
                        result = RedirectToAction("Details", "Residence",
                            new { id = model.ResidenceId });
                    }
                    else
                    {
                        logger.LogWarning(
                            "Edit POST denied — RoomId:{RoomId} UserId:{UserId}", id, userId);
                        result = StatusCode(AppConstants.HTTP_FORBIDDEN);
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error updating RoomId:{RoomId}", id);
                ModelState.AddModelError(string.Empty, "Failed to update the room. Please try again.");
                result = View(model);
            }

            return result;
        }

        //
        // FUNCTION : Delete()
        // DESCRIPTION : POST — accepts a request to delete a room. Validates that the room belongs to the user and performs a soft delete. Returns 403 if not authorized, 500 on error.
        // PARAMETERS : 
        // int id - The PK of the room to delete. This is used to identify which room to delete, and we will verify that it belongs to the user before allowing deletion.
        // int residenceId - The PK of the parent residence, used for redirecting back to the residence details page after deletion.
        // RETURNS :
        // return result - a redirect to the parent residence details page if successful, 403 Forbidden if the room does not belong to the user, or 500 Internal Server Error if an exception occurs.
        //
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, int residenceId)
        {
            IActionResult result;

            try
            {
                // 
                int userId = getCurrentUserId();
                bool success = await roomService.softDeleteRoom(id, userId);

                // If the service returns false, it means either the room doesn't exist or it doesn't belong to the user. In either case, we don't want to reveal that information, so we just return a generic 403 Forbidden.
                if (success)
                {
                    TempData["SuccessMessage"] = "Room removed.";
                    result = RedirectToAction("Details", "Residence", new { id = residenceId });
                }
                else
                {
                    logger.LogWarning(
                        "Delete denied — RoomId:{RoomId} UserId:{UserId}", id, userId);
                    result = StatusCode(AppConstants.HTTP_FORBIDDEN);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deleting RoomId:{RoomId}", id);
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR);
            }

            return result;
        }
    }
}
