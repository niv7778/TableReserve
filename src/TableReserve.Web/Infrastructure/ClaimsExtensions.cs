using System.Security.Claims;
using TableReserve.Core.Entities;
using TableReserve.Core.Models;

namespace TableReserve.Web.Infrastructure;

public static class ClaimsExtensions
{
    public const string RestaurantClaim = "restaurant_id";

    public static ClaimsPrincipal ToPrincipal(this AppUser user, string scheme)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role)
        };
        if (user.RestaurantId is int rid) claims.Add(new Claim(RestaurantClaim, rid.ToString()));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, scheme));
    }

    public static UserContext ToUserContext(this ClaimsPrincipal principal)
    {
        var id = int.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)
                           ?? throw new InvalidOperationException("Not signed in."));
        var role = principal.FindFirstValue(ClaimTypes.Role) ?? Roles.Diner;
        int? restaurantId = int.TryParse(principal.FindFirstValue(RestaurantClaim), out var rid) ? rid : null;
        return new UserContext(id, role, restaurantId);
    }

    public static bool IsAjax(this HttpRequest request) =>
        request.Headers["X-Requested-With"] == "XMLHttpRequest";
}
