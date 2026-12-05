namespace TableReserve.Web.Infrastructure;

/// <summary>Custom route constraint: {partySize:partysize} only matches whole numbers 1-20.</summary>
public class PartySizeRouteConstraint : IRouteConstraint
{
    public bool Match(HttpContext? httpContext, IRouter? route, string routeKey,
        RouteValueDictionary values, RouteDirection routeDirection)
    {
        if (!values.TryGetValue(routeKey, out var raw) || raw is null) return false;
        return int.TryParse(Convert.ToString(raw, System.Globalization.CultureInfo.InvariantCulture), out var n)
               && n is >= 1 and <= TableReserve.Core.Services.ReservationService.MaxPartySize;
    }
}
