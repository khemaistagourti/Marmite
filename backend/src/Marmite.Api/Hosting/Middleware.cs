using Marmite.Application.Abstractions;

namespace Marmite.Api.Hosting;

/// <summary>
/// Transforme les erreurs inattendues en réponses au format du contrat, sans jamais
/// exposer de détail technique (BR-012, BR-032).
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // Le client a interrompu la requête.
        }
        catch (ConcurrencyConflictException exception)
        {
            _logger.LogInformation(exception, "Concurrency conflict on {Path}", context.Request.Path);

            await Write(
                context,
                StatusCodes.Status409Conflict,
                new ApiError("Concurrency.Conflict", exception.Message));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unhandled exception on {Path}", context.Request.Path);

            await Write(
                context,
                StatusCodes.Status500InternalServerError,
                new ApiError("Server.Error", "An unexpected error occurred."));
        }
    }

    private static Task Write(HttpContext context, int status, ApiError error)
    {
        if (context.Response.HasStarted)
        {
            return Task.CompletedTask;
        }

        context.Response.Clear();
        context.Response.StatusCode = status;

        return context.Response.WriteAsJsonAsync(error);
    }
}

/// <summary>Sérialise les écritures avec le stockage en mémoire (voir <see cref="WriteSerializer"/>).</summary>
public sealed class SerializeWritesMiddleware
{
    private readonly RequestDelegate _next;

    public SerializeWritesMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, WriteSerializer serializer)
    {
        if (HttpMethods.IsGet(context.Request.Method) ||
            HttpMethods.IsHead(context.Request.Method) ||
            HttpMethods.IsOptions(context.Request.Method))
        {
            await _next(context);
            return;
        }

        using (await serializer.EnterAsync(context.RequestAborted))
        {
            await _next(context);
        }
    }
}
