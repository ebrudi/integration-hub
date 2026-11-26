using System.Globalization;
using System.Security.Claims;
using IntegrationHub.Domain;

namespace IntegrationHub.Infrastructure;

public static class UserSecurity
{
    public static readonly string[] Roles = ["Admin", "Integration Developer", "Operator", "Viewer"];
    public static bool ValidRole(string? role) => role != null && Roles.Contains(role, StringComparer.Ordinal);
    public static bool ValidUsername(string? name) => name is { Length: >= 3 and <= 100 } && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or '.');
    public static bool ValidPassword(string? password) => password is { Length: >= 16 and <= 256 };
    public static bool CanLogin(User? user, bool development) => user != null && user.IsActive && ValidRole(user.Role) && (development || !user.IsDevelopmentDemo);
    public static bool TokenCurrent(User? user, ClaimsPrincipal principal, bool development) => CanLogin(user, development)
        && principal.FindFirst(ClaimTypes.Name)?.Value == user!.Username
        && principal.FindFirst(ClaimTypes.Role)?.Value == user.Role
        && int.TryParse(principal.FindFirst("sv")?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var version)
        && version == user.SecurityVersion;
}
