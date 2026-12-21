using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace toir_api.Common;

public class ForbiddenException(string message) : Exception(message);

public class GlobalExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken ct)
    {
        var (statusCode, errorCode, message) = exception switch
        {
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "UNAUTHORIZED", exception.Message),
            ForbiddenException => (StatusCodes.Status403Forbidden, "FORBIDDEN", exception.Message),
            KeyNotFoundException => (StatusCodes.Status404NotFound, "NOT_FOUND", exception.Message),
            ArgumentException or InvalidOperationException => (StatusCodes.Status400BadRequest, "VALIDATION_ERROR", exception.Message),

            DbUpdateException { InnerException: PostgresException pg } => pg.SqlState switch
            {
                "23505" => (StatusCodes.Status409Conflict, "CONFLICT", "Запись с таким уникальным значением уже существует."),
                "23503" => (StatusCodes.Status409Conflict, "CONFLICT", "Операция невозможна: на запись ссылаются другие данные."),
                "23514" => (StatusCodes.Status400BadRequest, "CHECK_VIOLATION", $"Нарушено ограничение данных: {pg.ConstraintName}"),
                "P0001" => (StatusCodes.Status400BadRequest, "BUSINESS_RULE_VIOLATION", pg.MessageText),
                _ => (StatusCodes.Status400BadRequest, "DB_ERROR", pg.MessageText)
            },

            _ => (StatusCodes.Status500InternalServerError, "INTERNAL_ERROR", "Внутренняя ошибка сервера.")
        };

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(
            new ApiResponse<object>(false, null, message, errorCode), ct);

        return true;
    }
}