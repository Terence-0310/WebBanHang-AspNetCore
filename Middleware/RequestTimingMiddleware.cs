using System.Diagnostics;
namespace WebBanHang.Middleware;
public class RequestTimingMiddleware(RequestDelegate next, ILogger<RequestTimingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        try { await next(context); }
        finally
        {
            stopwatch.Stop();
            if (stopwatch.ElapsedMilliseconds > 500)
                logger.LogWarning("{Path} - {Status} - {Elapsed} ms", context.Request.Path, context.Response.StatusCode, stopwatch.ElapsedMilliseconds);
            else
                logger.LogInformation("{Path} - {Status} - {Elapsed} ms", context.Request.Path, context.Response.StatusCode, stopwatch.ElapsedMilliseconds);
        }
    }
}
