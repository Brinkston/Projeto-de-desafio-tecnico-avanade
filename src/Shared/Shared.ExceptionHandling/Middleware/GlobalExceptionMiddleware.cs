using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shared.ExceptionHandling.Exceptions;
using Shared.ExceptionHandling.Models;
using System.Net;
using System.Text.Json;

namespace Shared.ExceptionHandling.Middleware;

/// <summary>
/// Global exception handling middleware with consistent error responses
/// </summary>
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger, IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var correlationId = context.Response.Headers["X-Correlation-ID"].FirstOrDefault();
        var traceId = context.TraceIdentifier;

        // Log the exception with structured logging
        _logger.LogError(exception, 
            "Unhandled exception occurred. TraceId: {TraceId}, CorrelationId: {CorrelationId}, Path: {Path}, Method: {Method}",
            traceId, correlationId, context.Request.Path, context.Request.Method);

        var (statusCode, errorResponse) = MapExceptionToResponse(exception, traceId, correlationId);

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var jsonResponse = JsonSerializer.Serialize(new { error = errorResponse }, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        });

        await context.Response.WriteAsync(jsonResponse);
    }

    private (HttpStatusCode statusCode, ErrorResponse errorResponse) MapExceptionToResponse(Exception exception, string traceId, string? correlationId)
    {
        return exception switch
        {
            ValidationException validationEx => (
                HttpStatusCode.BadRequest,
                ErrorResponse.Create(
                    "VALIDATION_ERROR",
                    "One or more validation errors occurred",
                    validationEx.ValidationErrors,
                    traceId,
                    correlationId
                )
            ),
            
            BusinessLogicException businessEx => (
                HttpStatusCode.BadRequest,
                ErrorResponse.Create(
                    businessEx.ErrorCode,
                    businessEx.Message,
                    businessEx.Details,
                    traceId,
                    correlationId
                )
            ),
            
            ResourceNotFoundException notFoundEx => (
                HttpStatusCode.NotFound,
                ErrorResponse.Create(
                    "RESOURCE_NOT_FOUND",
                    notFoundEx.Message,
                    new { ResourceType = notFoundEx.ResourceType, ResourceId = notFoundEx.ResourceId },
                    traceId,
                    correlationId
                )
            ),
            
            ExternalServiceException serviceEx => (
                HttpStatusCode.BadGateway,
                ErrorResponse.Create(
                    "EXTERNAL_SERVICE_ERROR",
                    serviceEx.Message,
                    new { ServiceName = serviceEx.ServiceName, StatusCode = serviceEx.StatusCode },
                    traceId,
                    correlationId
                )
            ),
            
            UnauthorizedAccessException => (
                HttpStatusCode.Unauthorized,
                ErrorResponse.Create(
                    "UNAUTHORIZED",
                    "Access denied. Authentication required or insufficient permissions",
                    null,
                    traceId,
                    correlationId
                )
            ),
            
            ArgumentException argEx => (
                HttpStatusCode.BadRequest,
                ErrorResponse.Create(
                    "INVALID_ARGUMENT",
                    argEx.Message,
                    new { ParameterName = argEx.ParamName },
                    traceId,
                    correlationId
                )
            ),
            
            InvalidOperationException invalidOpEx => (
                HttpStatusCode.BadRequest,
                ErrorResponse.Create(
                    "INVALID_OPERATION",
                    invalidOpEx.Message,
                    null,
                    traceId,
                    correlationId
                )
            ),
            
            KeyNotFoundException => (
                HttpStatusCode.NotFound,
                ErrorResponse.Create(
                    "NOT_FOUND",
                    "The requested resource was not found",
                    null,
                    traceId,
                    correlationId
                )
            ),
            
            TimeoutException => (
                HttpStatusCode.RequestTimeout,
                ErrorResponse.Create(
                    "TIMEOUT",
                    "The request timed out",
                    null,
                    traceId,
                    correlationId
                )
            ),
            
            _ => (
                HttpStatusCode.InternalServerError,
                ErrorResponse.Create(
                    "INTERNAL_SERVER_ERROR",
                    _environment.IsDevelopment() ? exception.Message : "An internal server error occurred",
                    _environment.IsDevelopment() ? exception.StackTrace : null,
                    traceId,
                    correlationId
                )
            )
        };
    }
}