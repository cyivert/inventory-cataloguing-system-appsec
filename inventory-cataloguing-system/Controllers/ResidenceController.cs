/*
* FILE : ResidenceController.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This file implements the ResidenceController class, which manages CRUD operations for residences in the inventory cataloguing system. 
* The controller ensures that all operations are performed in the context of the authenticated user, allowing users to only access and modify their own residences. 
* It includes actions for listing residences, viewing residence details, creating new residences, editing existing residences, and performing soft deletes. 
* The controller also incorporates structured logging to track important events and errors related to residence management.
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
    // CLASS : ResidenceController
    // DESCRIPTION : This controller manages CRUD operations for residences, including listing, creating, editing, and soft-deleting residences.
    //
    [Authorize]
    public class ResidenceController : Controller
    {
        private readonly IResidenceService residenceService;
        private readonly ILogger<ResidenceController> logger;

        //
        // FUNCTION : ResidenceController()
        // DESCRIPTION : Injects residence and ogger via depency logger
        // PARAMETERS :
        // IResidenceService residenceService - handles residence-related business logic and data access, allowing the controller to perform operations on residences without directly interacting with the database.
        // ILogger<ResidenceController> logger - structured logger for logging information and errors related to residence operations, which can help developers track important events and diagnose issues in the application.
        // RETURNS : n/a
        //
        public ResidenceController(IResidenceService residenceService, ILogger<ResidenceController> logger)
        {
            this.residenceService = residenceService;
            this.logger = logger;
            return;
        }

        //
        // FUNCTION : getCurrentUserId()
        // DESCRIPTION : Helper method to extract the authenticated user's ID from claims. Returns 0 if the claim is missing or invalid, which should be handled by the service layer to prevent unauthorized access.
        // PARAMETERS : n/a
        // RETURNS :
        // return userId - int representing the authenticated user's ID, or 0 if not found/invalid
        //
        private int getCurrentUserId()
        {
            int userId = 0;

            // attempt to find the user ID claim in the authenticated user's claims
            System.Security.Claims.Claim? userIdClaim = User.FindFirst(AppConstants.CLAIM_USER_ID);

            // if the claim exists and can be parsed as an integer, set userId to the parsed value
            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int parsedId))
            {
                userId = parsedId;
            }

            return userId;
        }

        //
        // FUNCTION : Index()
        // DESCRIPTION : Reads the UserId claim to identify the current user, retrieves summary data (room count, item count, total value)
        //               for all active residences owned by that user, and passes the list to the Index view for display.
        // PARAMETERS : n/a
        // RETURNS :
        // return result - IActionResult that renders the Index view with the user's residence summaries, or returns a 500 status code if an error occurs during retrieval
        //
        public async Task<IActionResult> Index()
        {
            IActionResult result;

            // attempt to retrieve the current user's residence summaries, handling any exceptions that may occur during the process
            try
            {
                int userId = getCurrentUserId();
                List<ResidenceSummaryViewModel> summaries = await residenceService.getResidenceSummaries(userId);

                result = View(summaries);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading residence index for UserId:{UserId}", getCurrentUserId());

                result = StatusCode(AppConstants.HTTP_SERVER_ERROR);
            }

            return result;
        }

        //
        // FUNCTION : Details()
        // DESCRIPTION : Retrieves the summary view for a single residence, including room count, total item count, and total estimated value. Returns 403 if the residence is not owned by the current user.
        // PARAMETERS : 
        //   int id - PK of the residence to display
        // RETURNS :
        // return result - IActionResult that renders the Details view with the residence summary, or returns 403 if the residence is not owned by the user, or 500 if an error occurs during retrieval
        //
        public async Task<IActionResult> Details(int id)
        {
            IActionResult result;

            // attempt to retrieve the residence summary for the specified residence ID and current user, handling exceptions and ownership checks appropriately
            try
            {
                // get the current user's ID to ensure they can only access their own residences
                int userId = getCurrentUserId();
                ResidenceSummaryViewModel? summary = await residenceService.getResidenceSummary(id, userId);

                // if the summar is null then either the residence does not exist or it is not owned by the current user,
                // so log a warning and return a 403 Forbidden status code. Otherwise, render the Details view with the retrieved summary.
                if (summary == null)
                {
                    logger.LogWarning("Details denied — ResidenceId:{ResidenceId} UserId:{UserId}", id, userId);
                    result = StatusCode(AppConstants.HTTP_FORBIDDEN);
                }
                else
                {
                    result = View(summary);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading details for ResidenceId:{ResidenceId}", id);
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR);
            }

            return result;
        }

        //
        // FUNCTION : Create()
        // DESCRIPTION : GET — returns a view with an empty residence form. Pre-fills the country field with a default value.
        // PARAMETERS : n/a
        // RETURNS :
        // return result - IActionResult that renders the Create view with a new ResidenceFormViewModel, which has the Country property pre-filled with a default value from AppConstants
        //
        [HttpGet]
        public IActionResult Create()
        {
            ResidenceFormViewModel viewModel = new ResidenceFormViewModel
            {
                Country = AppConstants.DEFAULT_COUNTRY  // "CANADA" is default country of residence
            };
            IActionResult result = View(viewModel);
            return result;
        }

        //
        // FUNCTION : Create()
        // DESCRIPTION : POST — validates the submitted residence form and creates a new residence associated with the current user.
        // PARAMETERS : 
        //  ResidenceFormViewModel model - The form data submitted by the user to create a new residence. This model should include all necessary fields for creating a residence, such as address, city, province, etc.
        // RETURNS :
        // return result - IActionResult that redirects to the Details view of the newly created residence on success,
        //                 or re-renders the Create view with validation errors if the model state is invalid,
        //                 or returns a 500 status code if an error occurs during creation
        //
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ResidenceFormViewModel model)
        {
            IActionResult result;

            // Try to create a new residence using the submitted form data. If the model state is invalid, re-render the Create view with validation errors.
            // If the creation is successful, redirect to the Details view of the newly created residence.
            // If an exception occurs during the process, log the error and re-render the Create view with a generic error message.
            try
            {
                if (!ModelState.IsValid)
                {
                    result = View(model);
                }
                else
                {
                    int userId = getCurrentUserId();
                    Residence newResidence = await residenceService.createResidence(model, userId);
                    TempData["SuccessMessage"] = "Residence added successfully.";
                    result = RedirectToAction("Details", new { id = newResidence.ResidenceId });
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error creating residence for UserId:{UserId}",
                    getCurrentUserId());
                ModelState.AddModelError(string.Empty, "Failed to save the residence. Please try again.");
                result = View(model);
            }

            return result;
        }

        //
        // FUNCTION : Edit()
        // DESCRIPTION : GET — loads the existing residence data into a form for editing. Returns 403 if the residence is not owned by the current user.
        // PARAMETERS : 
        // int id - PK of the residence to edit (route value)
        // RETURNS :
        // return result - IActionResult that renders the Edit view with the existing residence data pre-filled in a ResidenceFormViewModel if the residence is owned by the current user,
        //
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            IActionResult result;

            try
            {
                int userId = getCurrentUserId();
                Residence? residence = await residenceService.getResidenceById(id, userId);

                // check if the residence exists and is owned by the current user. If not, log a warning and return a 403 Forbidden status code.
                if (residence == null)
                {
                    logger.LogWarning("Edit denied — ResidenceId:{ResidenceId} UserId:{UserId}", id, userId);
                    result = StatusCode(AppConstants.HTTP_FORBIDDEN);
                }
                else
                {
                    // map the retrieved residence data to a ResidenceFormViewModel to pre-fill the edit form fields, then render the Edit view with this view model.
                    ResidenceFormViewModel viewModel = new ResidenceFormViewModel
                    {
                        ResidenceId = residence.ResidenceId,
                        AddressLine1 = residence.AddressLine1,
                        AddressLine2 = residence.AddressLine2,
                        City = residence.City,
                        Province = residence.Province,
                        PostalCode = residence.PostalCode,
                        Country = residence.Country,
                        ResidenceType = residence.ResidenceType,
                        YearBuilt = residence.YearBuilt,
                        SquareFootage = residence.SquareFootage
                    };

                    result = View(viewModel);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading edit for ResidenceId:{ResidenceId}", id);
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR);
            }

            return result;
        }

        //
        // FUNCTION :  Edit()
        // DESCRIPTION : POST — validates the submitted residence form and updates the existing residence. Ensures the route ID matches the model ID to prevent tampering.
        // PARAMETERS : 
        // int id - PK of the residence to update (route value)
        // ResidenceFormViewModel model - The form data submitted by the user to update the residence.
        // RETURNS :
        // return result - IActionResult that redirects to the Details view of the updated residence on success,
        //
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ResidenceFormViewModel model)
        {
            IActionResult result;

            try
            {
                // make sure the route ID matches the model's ResidenceId to prevent tampering. If they don't match, log a warning and return a 403 Forbidden status code.
                model.ResidenceId = id;

                if (!ModelState.IsValid)
                {
                    result = View(model);
                }
                else
                {
                    int userId = getCurrentUserId();
                    bool success = await residenceService.updateResidence(model, userId);

                    if (success)
                    {
                        TempData["SuccessMessage"] = "Residence updated successfully.";
                        result = RedirectToAction("Details", new { id });
                    }
                    else
                    {
                        logger.LogWarning("Edit POST denied — ResidenceId:{ResidenceId} UserId:{UserId}", id, userId);
                        result = StatusCode(AppConstants.HTTP_FORBIDDEN);
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error updating ResidenceId:{ResidenceId}", id);
                ModelState.AddModelError(string.Empty, "Failed to update the residence. Please try again.");
                result = View(model);
            }

            return result;
        }

        //
        // FUNCTION : Delete()
        // DESCRIPTION : POST — performs a soft delete of the residence, marking it as deleted without removing it from the database. Returns 403 if the residence is not owned by the current user.
        // PARAMETERS : 
        // int id - PK of the residence to delete (route value)
        // RETURNS :
        // return result - IActionResult that redirects to the Index view on successful deletion, or returns a 403 Forbidden status code if the residence
        //                 is not owned by the current user, or returns a 500 status code if an error occurs during deletion
        //
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            IActionResult result;

            // attempt to perform a soft delete of the specified residence ID for the current user. If the deletion is successful, redirect to the Index view with a success message.
            try
            {
                int userId = getCurrentUserId();
                bool success = await residenceService.softDeleteResidence(id, userId);

                if (success)
                {
                    TempData["SuccessMessage"] = "Residence removed from your account.";
                    result = RedirectToAction("Index");
                }
                else
                {
                    logger.LogWarning(
                        "Delete denied — ResidenceId:{ResidenceId} UserId:{UserId}", id, userId);
                    result = StatusCode(AppConstants.HTTP_FORBIDDEN);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Error deleting ResidenceId:{ResidenceId}", id);
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR);
            }

            return result;
        }
    }
}
