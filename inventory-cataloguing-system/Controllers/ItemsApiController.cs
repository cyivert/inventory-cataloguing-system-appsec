/*
* FILE : ItemsApiController.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* REST API surface for Item resources. Returns and accepts JSON.
* Uses the same cookie authentication as the MVC controllers — no separate token needed.
*
* Endpoints:
*   GET    /api/items               - list all items belonging to the authenticated user
*   GET    /api/items/{id}          - get a single item by PK (must belong to user)
*   POST   /api/items               - create a new item in a specified room
*   DELETE /api/items/{id}          - soft-delete an item
*
* OWASP coverage:
*   A01 – Broken Access Control: [Authorize] + service-layer ownership checks
*   A03 – Injection: all queries go through EF Core parameterised LINQ — no raw SQL
*   A05 – Security Misconfiguration: explicit [ApiController] with model validation,
*          AntiForgery disabled for API (clients use same-origin cookie; stateless clients
*          may use X-Requested-With header)
*   A07 – Authentication Failures: unauthenticated requests get 401, not a redirect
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
    // CLASS : ItemsApiController
    // DESCRIPTION : JSON REST API for Item resources. All endpoints require authentication.
    //
    [Route("api/items")]
    [ApiController]
    [Authorize]
    public class ItemsApiController : ControllerBase
    {
        private readonly IItemService itemService;
        private readonly IAuditLogService auditLogService;
        private readonly ILogger<ItemsApiController> logger;

        // ── Bot / NHI detection: User-Agent fragments that indicate non-browser clients ──
        // Legitimate API clients (Postman, Swagger) are expected and tolerated;
        // these patterns flag automated tools and scrapers.
        private static readonly string[] BOT_UA_PATTERNS =
        {
            "python-requests", "libwww-perl", "curl/", "wget/",
            "scrapy", "go-http-client", "java/", "apache-httpclient",
            "okhttp", "axios/", "node-fetch", "got/", "aiohttp"
        };

        //
        // FUNCTION : ItemsApiController()
        // DESCRIPTION : Injects item service, audit log service, and logger via DI.
        // PARAMETERS :
        //   IItemService itemService                - item business logic
        //   IAuditLogService auditLogService        - audit log writes for BOLA / bot events
        //   ILogger<ItemsApiController> logger      - structured logger
        // RETURNS : n/a
        //
        public ItemsApiController(IItemService itemService, IAuditLogService auditLogService,
            ILogger<ItemsApiController> logger)
        {
            this.itemService = itemService;
            this.auditLogService = auditLogService;
            this.logger = logger;
            return;
        }

        //
        // FUNCTION : detectBot()
        // DESCRIPTION : Checks the request User-Agent against known automation tool signatures.
        //               Logs and audits if a bot pattern is found. Logs as warning regardless so
        //               ops teams see it in log aggregators even if the audit DB write fails.
        // PARAMETERS :
        //   int userId - authenticated user making the request
        // RETURNS : n/a (fire-and-log only — request is not blocked)
        //
        private async Task detectBot(int userId)
        {
            string ua = Request.Headers["User-Agent"].ToString();

            if (string.IsNullOrWhiteSpace(ua))
            {
                logger.LogWarning("NHI/Bot — missing User-Agent — UserId:{UserId} Path:{Path}",
                    userId, Request.Path);

                await auditLogService.writeLog(
                    userId, AppConstants.TABLE_USERS, userId,
                    AppConstants.AUDIT_BOT_DETECT,
                    new { Reason = "MissingUserAgent", Path = Request.Path.ToString() },
                    HttpContext.Connection.RemoteIpAddress?.ToString(), ua);

                return;
            }

            string uaLower = ua.ToLowerInvariant();
            string? matchedPattern = BOT_UA_PATTERNS.FirstOrDefault(p => uaLower.Contains(p));

            if (matchedPattern != null)
            {
                logger.LogWarning(
                    "NHI/Bot detected — UserId:{UserId} Pattern:{Pattern} UA:{UA}",
                    userId, matchedPattern, ua);

                await auditLogService.writeLog(
                    userId, AppConstants.TABLE_USERS, userId,
                    AppConstants.AUDIT_BOT_DETECT,
                    new { Reason = "BotUserAgent", MatchedPattern = matchedPattern, UserAgent = ua },
                    HttpContext.Connection.RemoteIpAddress?.ToString(), ua);
            }
        }

        //
        // FUNCTION : getCurrentUserId()
        // DESCRIPTION : Reads the UserId claim from the authenticated user's cookie.
        // PARAMETERS : n/a
        // RETURNS : int - authenticated user's ID, or 0 if claim is missing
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
        // FUNCTION : GetAll()
        // DESCRIPTION : GET /api/items — returns all non-deleted items belonging to the authenticated user,
        //               filtered optionally by query string parameters (search, categoryId, condition).
        // PARAMETERS :
        //   string? search      - partial text match on ItemName or Brand
        //   int? categoryId     - optional category filter
        //   string? condition   - optional condition filter (new/good/fair/poor)
        // RETURNS :
        //   200 OK with JSON array of items
        //   401 Unauthorized if not authenticated
        //
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? search,
            [FromQuery] int? categoryId, [FromQuery] string? condition)
        {
            IActionResult result;

            try
            {
                int userId = getCurrentUserId();

                // NHI/Bot check — log automated clients accessing the API
                await detectBot(userId);

                List<Item> items = await itemService.searchItems(userId, search, categoryId, condition);

                // Project to a safe DTO — do not expose navigation objects with circular refs
                var dto = items.Select(i => new
                {
                    i.ItemId,
                    i.ItemName,
                    i.Brand,
                    i.ModelNumber,
                    i.SerialNumber,
                    i.Condition,
                    i.PurchaseDate,
                    PurchasePrice = i.PurchasePrice.HasValue ? (double?)((double)i.PurchasePrice.Value) : null,
                    EstimatedValue = i.EstimatedValue.HasValue ? (double?)((double)i.EstimatedValue.Value) : null,
                    i.Description,
                    CategoryName = i.Category?.Name,
                    RoomName = i.Room?.RoomName,
                    i.ReceiptImagePath,
                    i.CreatedAt,
                    i.UpdatedAt
                });

                result = Ok(dto);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "API GetAll error for UserId:{UserId}", getCurrentUserId());
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR, new { error = "Failed to retrieve items." });
            }

            return result;
        }

        //
        // FUNCTION : GetById()
        // DESCRIPTION : GET /api/items/{id} — returns a single item by PK.
        //               Returns 404 if the item does not exist or does not belong to the user.
        // PARAMETERS :
        //   int id - route PK of the item
        // RETURNS :
        //   200 OK with JSON item object
        //   404 Not Found if item not accessible
        //
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            IActionResult result;

            try
            {
                int userId = getCurrentUserId();

                // NHI/Bot check — log automated clients
                await detectBot(userId);

                Item? item = await itemService.getItemById(id, userId);

                if (item == null)
                {
                    // ── BOLA detection ─────────────────────────────────────────────────
                    // If the item exists for another user, this is a cross-user probe.
                    // Log it — genuine 404s (item never existed) are not flagged.
                    bool itemExists = await itemService.itemExistsById(id);
                    if (itemExists)
                    {
                        logger.LogWarning(
                            "BOLA probe — UserId:{UserId} attempted GET /api/items/{ItemId} (belongs to another user)",
                            userId, id);

                        await auditLogService.writeLog(
                            userId, AppConstants.TABLE_ITEMS, id,
                            AppConstants.AUDIT_BOLA,
                            new { AttemptedItemId = id, RequestPath = $"GET /api/items/{id}" },
                            HttpContext.Connection.RemoteIpAddress?.ToString(),
                            Request.Headers["User-Agent"].ToString());
                    }

                    result = NotFound(new { error = "Item not found." });
                }
                else
                {
                    var dto = new
                    {
                        item.ItemId,
                        item.ItemName,
                        item.Brand,
                        item.ModelNumber,
                        item.SerialNumber,
                        item.Condition,
                        item.PurchaseDate,
                        PurchasePrice = item.PurchasePrice.HasValue ? (double?)((double)item.PurchasePrice.Value) : null,
                        EstimatedValue = item.EstimatedValue.HasValue ? (double?)((double)item.EstimatedValue.Value) : null,
                        item.Description,
                        CategoryName = item.Category?.Name,
                        RoomName = item.Room?.RoomName,
                        item.ReceiptImagePath,
                        item.CreatedAt,
                        item.UpdatedAt
                    };

                    result = Ok(dto);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "API GetById error — ItemId:{ItemId}", id);
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR, new { error = "Failed to retrieve item." });
            }

            return result;
        }

        //
        // FUNCTION : Create()
        // DESCRIPTION : POST /api/items — creates a new item from a JSON request body.
        //               Model validation is enforced by [ApiController] before the action runs.
        //               Service layer verifies the room belongs to the authenticated user.
        // PARAMETERS :
        //   ItemFormViewModel model - JSON body with item details
        // RETURNS :
        //   201 Created with the new item's ID
        //   400 Bad Request for invalid model
        //   403 Forbidden if the room does not belong to the user
        //
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ItemFormViewModel model)
        {
            IActionResult result;

            try
            {
                int userId = getCurrentUserId();
                Item newItem = await itemService.createItem(model, userId);
                result = CreatedAtAction(nameof(GetById), new { id = newItem.ItemId },
                    new { newItem.ItemId, newItem.ItemName });
            }
            catch (UnauthorizedAccessException)
            {
                logger.LogWarning("API Create forbidden — RoomId:{RoomId} UserId:{UserId}",
                    model.RoomId, getCurrentUserId());
                result = StatusCode(AppConstants.HTTP_FORBIDDEN, new { error = "You do not own that room." });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "API Create error");
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR, new { error = "Failed to create item." });
            }

            return result;
        }

        //
        // FUNCTION : Delete()
        // DESCRIPTION : DELETE /api/items/{id} — soft-deletes an item.
        //               Returns 404 if the item does not exist or does not belong to the user.
        // PARAMETERS :
        //   int id - route PK of the item to delete
        // RETURNS :
        //   204 No Content on success
        //   404 Not Found if item not accessible
        //
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            IActionResult result;

            try
            {
                int userId = getCurrentUserId();
                bool success = await itemService.softDeleteItem(id, userId);

                if (success)
                {
                    result = NoContent();
                }
                else
                {
                    result = NotFound(new { error = "Item not found or you do not have permission." });
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "API Delete error — ItemId:{ItemId}", id);
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR, new { error = "Failed to delete item." });
            }

            return result;
        }
    }
}
