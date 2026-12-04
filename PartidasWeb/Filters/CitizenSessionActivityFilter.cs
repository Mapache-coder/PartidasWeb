using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using PartidasWeb.Services;

namespace PartidasWeb.Filters;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class SinRenovacionCiudadanaAttribute : Attribute;

public sealed class CitizenSessionActivityFilter(CitizenSessionStore sessions) : IAsyncResultFilter
{
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        var http = context.HttpContext;
        var endpoint = http.GetEndpoint();
        var profile = http.User.FindFirstValue(CitizenIdentity.ProfileClaim);
        var rules = endpoint?.Metadata.GetOrderedMetadata<IAuthorizeData>();
        var municipal = profile == CitizenIdentity.InstitutionalProfile;
        var executed = await next();
        if (endpoint?.Metadata.GetMetadata<SinRenovacionCiudadanaAttribute>() is null &&
            endpoint?.Metadata.GetMetadata<IAllowAnonymous>() is null &&
            (municipal ? rules?.Any(data => !string.IsNullOrEmpty(data.Policy)) == true :
                profile == CitizenIdentity.CitizenProfile && rules?.Any(data => data.Policy == PortalPolicies.Ciudadano) == true) &&
            !executed.Canceled && executed.Exception is null && http.Response.StatusCode is >= 200 and < 400 &&
            context.ModelState.IsValid && IsSuccessfulResult(executed.Result) && IsInteractive(http.Request))
        {
            var ticket = await http.AuthenticateAsync(IdentityConstants.ApplicationScheme);
            if (CitizenSessionStore.ReadId(ticket.Properties) is { } session &&
                http.User.FindFirstValue(ClaimTypes.NameIdentifier) is { } userId)
                await sessions.RecordActivityAsync(session, userId, http.RequestAborted, municipal);
        }
    }

    private static bool IsInteractive(HttpRequest request) =>
        (HttpMethods.IsGet(request.Method) || HttpMethods.IsPost(request.Method)) &&
        request.Headers["Sec-Fetch-Mode"] == "navigate" && request.Headers["Sec-Fetch-User"] == "?1";

    private static bool IsSuccessfulResult(IActionResult result) => result switch
    {
        ChallengeResult or ForbidResult or PartialViewResult => false,
        ViewResult view => view.StatusCode is null or >= 200 and < 400,
        IStatusCodeActionResult status => status.StatusCode is null or >= 200 and < 400,
        FileResult or RedirectToActionResult or LocalRedirectResult => true,
        _ => false
    };
}
