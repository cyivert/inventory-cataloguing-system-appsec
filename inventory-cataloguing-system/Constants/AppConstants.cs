/*
 * FILE       : AppConstants.cs
 * PROJECT    : Secure Client–Server Application
 * PROGRAMMERS: Cy Iver Torrefranca
 * DESCRIPTION:
 *   Centralising constants here means magic numbers / strings never appear.
 */

namespace inventory_cataloguing_system.Constants
{
    public class AppConstants
    {
        // Authentication
        public const string AUTH_COOKIE_NAME = "InventoryAuth";
        public const string CLAIM_USER_ID = "UserId";
        public const string CLAIM_EMAIL = "Email";
        public const string CLAIM_FULL_NAME = "FullName";

        // Password rules
        // Regex enforces: min 8 chars, 1 uppercase, 1 lowercase, 1 digit, 1 special
        // Allowed special characters: @ $ ! % * ? & # ^ ( ) - _ + =
        public const string PASSWORD_REGEX = @"^(?=.*[A-Z])(?=.*[a-z])(?=.*\d)(?=.*[@$!%*?&#^()\-_+=])[A-Za-z\d@$!%*?&#^()\-_+=]{8,}$";
        public const int PASSWORD_MIN_LENGTH = 8;
        public const int BCRYPT_WORK_FACTOR = 12;   // cost factor for BCrypt hashing

        // Postal code (Canada)
        public const string POSTAL_CODE_REGEX = @"^[ABCEGHJKLMNPRSTVXY]\d[ABCEGHJKLMNPRSTVWXYZ] ?\d[ABCEGHJKLMNPRSTVWXYZ]\d$";

        // Default field values
        public const string DEFAULT_COUNTRY = "Canada";

        // Item condition options
        public const string CONDITION_NEW = "new";
        public const string CONDITION_GOOD = "good";
        public const string CONDITION_FAIR = "fair";
        public const string CONDITION_POOR = "poor";

        // Floor level sentinels
        public const int FLOOR_BASEMENT = 0;
        public const int FLOOR_GROUND = 1;

        // Audit action types
        public const string AUDIT_CREATE = "CREATE";
        public const string AUDIT_UPDATE = "UPDATE";
        public const string AUDIT_DELETE = "DELETE";

        // Data table names (for audit logging)
        public const string TABLE_RESIDENCES = "Residences";
        public const string TABLE_ROOMS = "Rooms";
        public const string TABLE_ITEMS = "Items";

        // Soft delete flags
        public const bool SOFT_DELETED = true;
        public const bool NOT_DELETED = false;

        // Database field length limits (for validation and schema consistency)
        public const int LEN_USERNAME = 50;
        public const int LEN_EMAIL = 256;
        public const int LEN_NAME = 50;
        public const int LEN_PHONE = 20;
        public const int LEN_ADDRESS_LINE1 = 200;
        public const int LEN_ADDRESS_LINE2 = 100;
        public const int LEN_CITY = 100;
        public const int LEN_PROVINCE = 50;
        public const int LEN_POSTAL_CODE = 7;
        public const int LEN_COUNTRY = 50;
        public const int LEN_RESIDENCE_TYPE = 50;
        public const int LEN_ROOM_NAME = 100;
        public const int LEN_NOTES = 500;
        public const int LEN_ITEM_NAME = 100;
        public const int LEN_BRAND = 100;
        public const int LEN_MODEL_NUMBER = 100;
        public const int LEN_SERIAL_NUMBER = 100;
        public const int LEN_CONDITION = 20;
        public const int LEN_DESCRIPTION = 500;
        public const int LEN_AUDIT_TABLE_NAME = 50;
        public const int LEN_AUDIT_ACTION = 20;

        // Password hash length (BCrypt produces 60-character hashes)
        public const int LEN_PASSWORD_HASH = 60;

        // HTTP status codes used explicitly in controllers
        public const int HTTP_FORBIDDEN = 403;
        public const int HTTP_NOT_FOUND = 404;
        public const int HTTP_SERVER_ERROR = 500;

        // User roles:
        public const string ROLE_ADMIN = "Admin";
        public const string ROLE_USER = "User";

        // Account lockout:
        // Lock after this many consecutive failed logins
        public const int MAX_FAILED_LOGIN_ATTEMPTS = 5;
        // Duration in minutes the account stays locked before auto-unlock
        public const int LOCKOUT_DURATION_MINUTES = 15;

        // Audit actions (additional):
        public const string AUDIT_LOCK = "LOCK";
        public const string AUDIT_UNLOCK = "UNLOCK";
        public const string AUDIT_VIEW = "VIEW";            // read-access events (profile page access)
        public const string AUDIT_ADMIN_LOGIN = "ADMIN_LOGIN";  // admin-role sign-in (break-glass equivalent)
        public const string AUDIT_CRED_STUFF = "CRED_STUFF";   // credential stuffing pattern from an IP
        public const string AUDIT_BOLA = "BOLA";                // cross-user resource probe (broken object-level auth)
        public const string AUDIT_INPUT_PROBE = "INPUT_PROBE";  // SQLi / XSS pattern detected in request
        public const string AUDIT_RATE_LIMIT = "RATE_LIMIT";   // API rate limit exceeded by a client
        public const string AUDIT_PRIV_ESC = "PRIV_ESC";       // user promoted to Admin (privilege escalation event)
        public const string AUDIT_BOT_DETECT = "BOT_DETECT";   // non-human User-Agent on API endpoint
        public const string TABLE_USERS = "Users";

        // Security thresholds:
        // Credential stuffing: flag an IP after this many failed logins within the window
        public const int CRED_STUFF_THRESHOLD = 10;
        public const int CRED_STUFF_WINDOW_MINUTES = 5;
        // API rate limit: max requests per minute per IP on /api/* routes
        public const int API_RATE_LIMIT_PER_MINUTE = 60;

        // File upload:
        // 5 MB hard limit on receipt / image uploads
        public const long MAX_UPLOAD_SIZE_BYTES = 5L * 1024 * 1024;
        public const int MAX_UPLOAD_SIZE_MB = 5;
        // Sub-folder under wwwroot where item receipts are stored
        public const string UPLOAD_DIR_ITEMS = "uploads/items";
        // Sub-folder under wwwroot where profile pictures are stored
        public const string UPLOAD_DIR_AVATARS = "uploads/avatars";
        // Allowed extensions (checked alongside magic bytes)
        public static readonly string[] ALLOWED_IMAGE_EXTENSIONS = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };

        // Auth claims
        // Stored in cookie so avatar renders in layout without a DB round-trip
        public const string CLAIM_PROFILE_PIC = "ProfilePicture";

        // ── Field lengths (new)
        public const int LEN_IP_ADDRESS = 45;    // covers full IPv6 addresses
        public const int LEN_USER_AGENT = 500;
        public const int LEN_ROLE = 20;
        public const int LEN_FILE_PATH = 500;
    }
}
