using System.Diagnostics;
using Microsoft.AspNetCore.Mvc.Filters;

namespace TableReserve.Web.Filters;

/// <summary>Custom action filter: logs every action with the caller, route and elapsed time.</summary>
public class LogActionFilter : IActionFilter
{
    private const string StopwatchKey = "LogActionFilter.Stopwatch";
    private readonly ILogger<LogActionFilter> _logger;

    public LogActionFilter(ILogger<LogActionFilter> logger) => _logger = logger;

    public void OnActionExecuting(ActionExecutingContext context) =>
        context.HttpContext.Items[StopwatchKey] = Stopwatch.StartNew();

    public void OnActionExecuted(ActionExecutedContext context)
    {
        if (context.HttpContext.Items[StopwatchKey] is not Stopwatch sw) return;
        sw.Stop();

        _logger.LogInformation(
            "{Action} by {User} finished in {Elapsed} ms ({Outcome})",
            context.ActionDescriptor.DisplayName,
            context.HttpContext.User.Identity?.Name ?? "anonymous",
            sw.ElapsedMilliseconds,
            context.Exception is null ? "ok" : context.Exception.GetType().Name);
    }
}
