using FitCast.Api.Interfaces.Helpers;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace FitCast.Api.Helpers
{
    public class CurrentUserAccessor(IHttpContextAccessor httpContextAccessor) : ICurrentUserAccessor
    {
        public int GetUserId()
        {
            var sub = httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            
            if(sub is null || !int.TryParse(sub, out var id))
            {
                throw new InvalidOperationException("No authenticated user id on request.");
            }
            return id;

        }
    }
}
