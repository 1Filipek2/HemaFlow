using HemaFlow.Application;
using HemaFlow.Domain;
using HemaFlow.Infrastructure;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HemaFlow.Api.Http;

public sealed class HemaFlowExceptionHandler(IProblemDetailsService problemDetails,
    ILogger<HemaFlowExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        var problem = CreateProblem(exception);
        if (problem.Status >= StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Request failed with {Code}", problem.Extensions["code"]);

        http.Response.StatusCode = problem.Status!.Value;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    private static ProblemDetails CreateProblem(Exception exception)
    {
        var (status, code, title, detail) = exception switch
        {
            RuleViolationException rule =>
                (StatusCodes.Status409Conflict, rule.Code, rule.Title, rule.Message),
            InvalidInputException =>
                (StatusCodes.Status400BadRequest, ErrorCodes.InvalidInput, "Invalid input", exception.Message),
            InvalidCredentialsException =>
                (StatusCodes.Status401Unauthorized, ErrorCodes.InvalidCredentials, "Login failed", exception.Message),
            ForbiddenException =>
                (StatusCodes.Status403Forbidden, ErrorCodes.Forbidden, "Operation not allowed for this user",
                    exception.Message),
            StaleVersionException =>
                (StatusCodes.Status409Conflict, ErrorCodes.StaleVersion, "The record was changed by someone else",
                    exception.Message),
            BloodUnitTakenException =>
                (StatusCodes.Status409Conflict, ErrorCodes.BloodUnitTaken, "The blood unit was taken by someone else",
                    exception.Message),
            PreconditionRequiredException =>
                (StatusCodes.Status428PreconditionRequired, ErrorCodes.PreconditionRequired,
                    "Record version is required", exception.Message),
            NotFoundException =>
                (StatusCodes.Status404NotFound, ErrorCodes.NotFound, "Record not found", exception.Message),
            _ when DatabaseErrors.IsUnavailable(exception) =>
                (StatusCodes.Status503ServiceUnavailable, ErrorCodes.DatabaseUnavailable,
                    "Database is not available", "Try again later. Check the record before repeating a change."),
            _ when DatabaseErrors.IsInvalidText(exception) =>
                (StatusCodes.Status400BadRequest, ErrorCodes.InvalidInput, "Invalid input",
                    "The text contains a character that is not allowed."),
            DbUpdateConcurrencyException =>
                (StatusCodes.Status409Conflict, ErrorCodes.ConcurrentUpdate,
                    "Someone else changed the record in the meantime", "Load the record again and repeat the change."),
            DbUpdateException =>
                (StatusCodes.Status409Conflict, ErrorCodes.ConstraintViolation,
                    "The operation violates database constraints",
                    "The record is referenced by other records or violates uniqueness."),
            _ =>
                (StatusCodes.Status500InternalServerError, ErrorCodes.InternalError, "Unexpected server error",
                    "The error was logged."),
        };

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Type = ErrorCodes.TypeUri(code),
        };
        problem.Extensions["code"] = code;
        if (exception is StaleVersionException stale) problem.Extensions["currentVersion"] = stale.CurrentVersion;
        return problem;
    }
}