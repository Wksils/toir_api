using System.Security.Claims;

namespace toir_api.Common;

public static class UserClaimsExtensions
{
    public static int GetUserId(this ClaimsPrincipal user)
        => int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub")!);

    public static string GetRole(this ClaimsPrincipal user)
        => user.FindFirstValue(ClaimTypes.Role) ?? "";

    public static int? GetWorkshopId(this ClaimsPrincipal user)
        => int.TryParse(user.FindFirstValue("workshop_id"), out var id) ? id : null;

    public static int? GetCrewId(this ClaimsPrincipal user)
        => int.TryParse(user.FindFirstValue("crew_id"), out var id) ? id : null;
}