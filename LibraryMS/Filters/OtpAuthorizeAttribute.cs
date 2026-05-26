using LibraryMS.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LibraryMS.Filters
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class OtpAuthorizeAttribute : Attribute, IAsyncAuthorizationFilter
    {
        public Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var httpContext = context.HttpContext;

            // Let anonymous endpoints behave normally.
            if (context.ActionDescriptor.EndpointMetadata.Any(m => m is Microsoft.AspNetCore.Authorization.AllowAnonymousAttribute))
            {
                return Task.CompletedTask;
            }

            if (httpContext.User.Identity?.IsAuthenticated != true)
            {
                var returnUrl = $"{httpContext.Request.Path}{httpContext.Request.QueryString}";
                context.Result = new RedirectToActionResult("Login", "Account", new { returnUrl });
                return Task.CompletedTask;
            }

            var otpVerified = httpContext.Session.GetString(OtpService.SessionVerifiedKey);
            if (!string.Equals(otpVerified, bool.TrueString, StringComparison.OrdinalIgnoreCase))
            {
                var returnUrl = $"{httpContext.Request.Path}{httpContext.Request.QueryString}";
                context.Result = new RedirectToActionResult("Login", "Account", new { returnUrl });
            }

            return Task.CompletedTask;
        }
    }
}
