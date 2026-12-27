using System.Diagnostics;
using SkillSnap.Api.Caching;

namespace SkillSnap.Api.Diagnostics;

public sealed class RequestInstrumentationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestInstrumentationMiddleware> _logger;

    public RequestInstrumentationMiddleware(RequestDelegate next, ILogger<RequestInstrumentationMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        QueryCountInterceptor.Reset(context);
        Stopwatch stopwatch = Stopwatch.StartNew();

        context.Response.OnStarting(() =>
        {
            stopwatch.Stop();
            string cacheState = context.Items.TryGetValue(PortfolioCacheService.CacheStateItemKey, out object? value)
                && value is string state
                    ? state
                    : "BYPASS";

            context.Response.Headers["X-SkillSnap-Duration-Ms"] = stopwatch.Elapsed.TotalMilliseconds.ToString("0.000");
            context.Response.Headers["X-SkillSnap-Query-Count"] = QueryCountInterceptor.GetCount(context).ToString();
            context.Response.Headers["X-SkillSnap-Cache"] = cacheState;
            return Task.CompletedTask;
        });

        await _next(context);

        _logger.LogInformation(
            "SkillSnap request {Method} {Path} completed in {DurationMs} ms with {QueryCount} database commands and cache {CacheState}.",
            context.Request.Method,
            context.Request.Path.Value,
            stopwatch.Elapsed.TotalMilliseconds,
            QueryCountInterceptor.GetCount(context),
            context.Items.TryGetValue(PortfolioCacheService.CacheStateItemKey, out object? cacheValue) ? cacheValue : "BYPASS");
    }
}
