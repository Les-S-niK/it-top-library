using System.Security.Claims;

namespace Security;

public static class ClaimsPrincipalExtensions
{
    public const string ActorTypeClaim = "actor_type";
    public const string FirstNameClaim = "first_name";
    public const string LastNameClaim = "last_name";

    public static uint GetUserId(this ClaimsPrincipal user) =>
        uint.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static string? GetActorType(this ClaimsPrincipal user) =>
        user.FindFirstValue(ActorTypeClaim);

    public static string? GetRole(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.Role);
}
