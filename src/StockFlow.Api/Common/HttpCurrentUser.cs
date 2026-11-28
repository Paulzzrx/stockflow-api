using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using StockFlow.Application.Abstractions;

namespace StockFlow.Api.Common;

internal sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid? UserId =>
        Guid.TryParse(httpContextAccessor.HttpContext?.User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id) ? id : null;
}
