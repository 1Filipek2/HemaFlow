namespace HemaFlow.Api.Http;

public static class ErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string InvalidInput = "INVALID_INPUT";
    public const string Unauthorized = "UNAUTHORIZED";
    public const string InvalidCredentials = "INVALID_CREDENTIALS";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string MethodNotAllowed = "METHOD_NOT_ALLOWED";
    public const string UnsupportedMediaType = "UNSUPPORTED_MEDIA_TYPE";
    public const string ConcurrentUpdate = "CONCURRENT_UPDATE";
    public const string BloodUnitTaken = "BLOOD_UNIT_TAKEN";
    public const string StaleVersion = "STALE_VERSION";
    public const string PreconditionRequired = "PRECONDITION_REQUIRED";
    public const string ConstraintViolation = "CONSTRAINT_VIOLATION";
    public const string DatabaseUnavailable = "DATABASE_UNAVAILABLE";
    public const string InternalError = "INTERNAL_ERROR";

    public static string TypeUri(string code) => $"https://hemaflow.local/errors/{code}";

    public static void ApplyCode(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        problem.Instance ??= context.HttpContext.Request.Path;
        if (problem.Extensions.ContainsKey("code")) return;

        var (code, title) = problem.Status switch
        {
            StatusCodes.Status400BadRequest => (ValidationFailed, "Invalid input"),
            StatusCodes.Status401Unauthorized => (Unauthorized, "Login required"),
            StatusCodes.Status403Forbidden => (Forbidden, "Operation not allowed for this user"),
            StatusCodes.Status404NotFound => (NotFound, "Record not found"),
            StatusCodes.Status405MethodNotAllowed => (MethodNotAllowed, "Method not allowed"),
            StatusCodes.Status415UnsupportedMediaType => (UnsupportedMediaType, "Unsupported request body format"),
            _ => ($"HTTP_{problem.Status}", problem.Title),
        };

        problem.Title = title;
        problem.Type = TypeUri(code);
        problem.Extensions["code"] = code;
    }
}