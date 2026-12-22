using Microsoft.AspNetCore.Mvc;

namespace Middleware;

public class ExceptionHandlingMiddleware(RequestDelegate next,
                                         ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            await HandleAsync(context, ex);
        }
    }

    private async Task HandleAsync(HttpContext context, Exception ex)
    {
        var (status, title, detail) = ex switch
        {
            InvalidOperationException ioe =>
                (StatusCodes.Status409Conflict, "Conflict", ioe.Message),
            ArgumentException ae =>
                (StatusCodes.Status400BadRequest, "Invalid argument", ae.Message),
            KeyNotFoundException knf =>
                (StatusCodes.Status404NotFound, "Not found", knf.Message),
            UnauthorizedAccessException =>
                (StatusCodes.Status403Forbidden, "Forbidden",
                 "You do not have permission to perform this action."),
            _ =>
                (StatusCodes.Status500InternalServerError, "Internal server error",
                 "An unexpected error occurred.")
        };

        if (status >= 500)
            logger.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method,
                            context.Request.Path);
        else
            logger.LogWarning(ex, "Handled exception ({Status}) for {Method} {Path}", status,
                              context.Request.Method, context.Request.Path);

        if (context.Response.HasStarted)
            return;

        context.Response.Clear();
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path,
        };
        problem.Extensions["traceId"] = context.TraceIdentifier;

        await context.Response.WriteAsJsonAsync(problem);
    }
}
