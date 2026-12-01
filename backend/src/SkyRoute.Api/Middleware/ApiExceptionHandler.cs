using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SkyRoute.Application.Common;

namespace SkyRoute.Api.Middleware;

public sealed class ApiExceptionHandler : IExceptionHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is ValidationException validation)
        {
            await WriteValidationAsync(httpContext, validation, cancellationToken);
            return true;
        }

        var (status, title, detail, type) = exception switch
        {
            NotFoundException notFound => (
                StatusCodes.Status404NotFound,
                "Not Found",
                notFound.Message,
                "https://tools.ietf.org/html/rfc9110#section-15.5.5"),
            AllProvidersFailedException => (
                StatusCodes.Status503ServiceUnavailable,
                "Service Unavailable",
                "No airline provider is available right now. Please try again.",
                "https://tools.ietf.org/html/rfc9110#section-15.6.4"),
            _ => (
                StatusCodes.Status500InternalServerError,
                "An unexpected error occurred.",
                (string?)null,
                "https://tools.ietf.org/html/rfc9110#section-15.6.1")
        };

        await WriteProblemAsync(httpContext, status, title, detail, type, cancellationToken);
        return true;
    }

    private static async Task WriteValidationAsync(
        HttpContext httpContext,
        ValidationException validation,
        CancellationToken cancellationToken)
    {
        var errors = validation.Errors
            .GroupBy(error => ToCamelCase(error.PropertyName))
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.ErrorMessage).ToArray());

        var problem = new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "One or more validation errors occurred.",
            Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1"
        };

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
        await httpContext.Response.WriteAsJsonAsync(
            problem,
            JsonOptions,
            "application/problem+json",
            cancellationToken);
    }

    private static async Task WriteProblemAsync(
        HttpContext httpContext,
        int status,
        string title,
        string? detail,
        string type,
        CancellationToken cancellationToken)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Type = type
        };

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(
            problem,
            JsonOptions,
            "application/problem+json",
            cancellationToken);
    }

    private static string ToCamelCase(string? propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
            return string.Empty;

        return string.Join(
            '.',
            propertyName.Split('.').Select(segment => JsonNamingPolicy.CamelCase.ConvertName(segment)));
    }
}
