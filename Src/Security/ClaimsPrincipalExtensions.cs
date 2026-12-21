using System.Security.Claims;

namespace Security;

public static class ClaimsPrincipalExtensions
{
    public const string ActorTypeClaim = "actor_type";
    public const string FirstNameClaim = "first_name";
    public const string LastNameClaim = "last_name";

    public static bool TryGetUserId(this ClaimsPrincipal user, out uint id)
    {
        id = 0;
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return uint.TryParse(raw, out id);
    }

    public static string? GetActorType(this ClaimsPrincipal user) =>
        user.FindFirstValue(ActorTypeClaim);

    public static string? GetRole(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.Role);
}
