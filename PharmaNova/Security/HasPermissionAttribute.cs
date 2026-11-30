using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using PharmaNova.Services;

namespace PharmaNova.Security
{
    public class HasPermissionAttribute : TypeFilterAttribute
    {
        public HasPermissionAttribute(string menu, string action) : base(typeof(PermissionFilter))
        {
            Arguments = new object[] { menu, action };
        }
    }

    public class PermissionFilter : IAsyncAuthorizationFilter
    {
        private readonly IPermissionService _permissions;
        private readonly string _menu;
        private readonly string _action;

        public PermissionFilter(IPermissionService permissions, string menu, string action)
        {
            _permissions = permissions;
            _menu = menu;
            _action = action;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            if (context.HttpContext.User.Identity?.IsAuthenticated != true)
            {
                context.Result = new ChallengeResult();
                return;
            }

            if (!await _permissions.HasAsync(_menu, _action))
            {
                context.Result = new ForbidResult();
            }
        }
    }
}