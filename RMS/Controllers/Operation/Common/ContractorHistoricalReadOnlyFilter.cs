using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Reflection;

namespace RMS.Controllers.Operation.Common;

public sealed class ContractorHistoricalReadOnlyFilter(ApplicationDbContext context) : IAsyncActionFilter
{
    private static readonly string[] ReadActionPrefixes =
    {
        "Get", "List", "Calculate", "Check", "Show", "Load", "Find", "Search", "Preview", "Export", "Report"
    };

    private static readonly string[] OwnerPropertyNames =
    {
        "BarAvordUserId", "BarAvordId", "BaravordId"
    };

    public async Task OnActionExecutionAsync(ActionExecutingContext contextExecuting, ActionExecutionDelegate next)
    {
        string httpMethod = contextExecuting.HttpContext.Request.Method;
        if (httpMethod != HttpMethods.Post &&
            httpMethod != HttpMethods.Put &&
            httpMethod != HttpMethods.Patch &&
            httpMethod != HttpMethods.Delete)
        {
            await next();
            return;
        }

        string actionName = contextExecuting.ActionDescriptor.RouteValues.TryGetValue("action", out var action)
            ? action ?? string.Empty
            : string.Empty;

        if (ReadActionPrefixes.Any(prefix =>
                actionName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
        {
            await next();
            return;
        }

        foreach (var actionArgument in contextExecuting.ActionArguments)
        {
            if (!OwnerPropertyNames.Any(name =>
                    string.Equals(name, actionArgument.Key, StringComparison.OrdinalIgnoreCase)))
                continue;

            Guid directOwnerId = actionArgument.Value switch
            {
                Guid guid => guid,
                string text when Guid.TryParse(text, out Guid parsed) => parsed,
                _ => Guid.Empty
            };

            if (directOwnerId != Guid.Empty &&
                await ContractorBarAvordEditGuard.IsReadOnlyAsync(
                    context, contextExecuting.HttpContext.User, directOwnerId))
            {
                contextExecuting.Result = new JsonResult("READONLY")
                {
                    StatusCode = StatusCodes.Status403Forbidden
                };
                return;
            }
        }

        foreach (object? argument in contextExecuting.ActionArguments.Values)
        {
            if (argument == null) continue;

            foreach (string propertyName in OwnerPropertyNames)
            {
                PropertyInfo? property = argument.GetType().GetProperty(
                    propertyName,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);

                if (property == null) continue;

                object? value = property.GetValue(argument);
                Guid ownerId = value switch
                {
                    Guid guid => guid,
                    string text when Guid.TryParse(text, out Guid parsed) => parsed,
                    _ => Guid.Empty
                };

                if (ownerId == Guid.Empty) continue;

                if (await ContractorBarAvordEditGuard.IsReadOnlyAsync(
                        context, contextExecuting.HttpContext.User, ownerId))
                {
                    contextExecuting.Result = new JsonResult("READONLY")
                    {
                        StatusCode = StatusCodes.Status403Forbidden
                    };
                    return;
                }
            }
        }

        await next();
    }
}
