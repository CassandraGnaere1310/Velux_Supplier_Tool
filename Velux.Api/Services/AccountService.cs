using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Velux.Api.Data;
using Velux.Shared.Model;

namespace Velux.Api.Services;

// Login: tjekker e-mail og password og laver de oplysninger, der lægges i brugerens token.
public class AccountService(AppDbContext db, IPasswordHasher<User> hasher)
{
    // Navnet på det felt i tokenen, der holder leverandørens id.
    public const string SupplierIdClaim = "velux:supplier_id";

    // Returnerer brugeren, hvis e-mail og password passer og brugeren er aktiv. Ellers null.
    public async Task<User?> ValidateAsync(string email, string password)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalized);
        if (user is null || !user.IsActive) return null;

        // Passwordet sammenlignes med det gemte hash.
        var result = hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result == PasswordVerificationResult.Failed ? null : user;
    }

    // Laver oplysningerne til tokenen: id, navn, rolle og evt. leverandør.
    public static ClaimsPrincipal CreatePrincipal(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Role, user.Role)
        };
        if (user.SupplierId is Guid supplierId) claims.Add(new Claim(SupplierIdClaim, supplierId.ToString()));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, BearerTokenDefaults.AuthenticationScheme));
    }

    // Henter den indloggede bruger. Null, hvis brugeren er blevet deaktiveret.
    public Task<User?> GetUserAsync(Guid id) =>
        db.Users.AsNoTracking().Include(u => u.Supplier).FirstOrDefaultAsync(u => u.Id == id && u.IsActive);
}

// Hjælpemetoder, der læser oplysninger fra den indloggede brugers token. Bruges i controllerne.
public static class ClaimsPrincipalExtensions
{
    // Brugerens id.
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

    // Leverandørens id for en Supplier Representative. Null for VELUX-medarbejdere.
    public static Guid? OwnSupplierId(this ClaimsPrincipal user)
    {
        if (!user.IsInRole(UserRoles.SupplierRepresentative)) return null;
        return Guid.TryParse(user.FindFirstValue(AccountService.SupplierIdClaim), out var id) ? id : Guid.Empty;
    }

    // Må brugeren se denne leverandørs data? VELUX-medarbejdere må se alle, en leverandør kun sig selv.
    public static bool CanAccessSupplier(this ClaimsPrincipal user, Guid supplierId) =>
        user.OwnSupplierId() is not Guid own || own == supplierId;
}
