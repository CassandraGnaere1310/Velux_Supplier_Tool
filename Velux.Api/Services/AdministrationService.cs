using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Velux.Api.Data;
using Velux.Shared.Model;

namespace Velux.Api.Services;

// Administratorens opgaver: brugere, valutakurser og kategorier,
// samt Procurements tekniske krav.
public class AdministrationService(AppDbContext db, IPasswordHasher<User> hasher)
{
    // Alle brugere med deres leverandør.
    public Task<List<User>> GetUsersAsync() =>
        db.Users.AsNoTracking().Include(u => u.Supplier).OrderBy(u => u.Name).ToListAsync();

    // Opretter eller retter en bruger.
    public async Task<(User? Saved, List<string> Errors)> SaveUserAsync(SaveUserRequest input, Guid currentUserId)
    {
        var errors = new List<string>();
        var email = input.Email.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(input.Name)) errors.Add("Enter a name.");
        if (!email.Contains('@')) errors.Add("Enter a valid email.");
        else if (await db.Users.AnyAsync(u => u.Email.ToLower() == email && u.Id != input.Id)) errors.Add("The email is already in use.");
        if (!UserRoles.All.Contains(input.Role)) errors.Add("Choose a role.");
        if (input.Role == UserRoles.SupplierRepresentative && input.SupplierId is null)
            errors.Add("A Supplier Representative must belong to a supplier.");

        // En ny bruger skal have et password. En eksisterende bruger beholder sit, hvis feltet er tomt.
        var newPassword = input.NewPassword ?? "";
        if ((input.Id is null || newPassword != "") && newPassword.Length < 8) errors.Add("The password must be at least 8 characters.");

        // Administratoren må ikke låse sig selv ude.
        if (input.Id == currentUserId && (!input.IsActive || input.Role != UserRoles.Administrator))
            errors.Add("You cannot deactivate your own account or remove your own administrator role.");
        if (errors.Count > 0) return (null, errors);

        // Find brugeren, eller opret en ny.
        var user = input.Id is Guid id ? await db.Users.FirstOrDefaultAsync(u => u.Id == id) : null;
        if (user is null)
        {
            user = new User();
            db.Users.Add(user);
        }
        user.Name = input.Name.Trim();
        user.Email = email;
        user.Role = input.Role;
        user.IsActive = input.IsActive;
        // Kun en Supplier Representative hører til en leverandør.
        user.SupplierId = input.Role == UserRoles.SupplierRepresentative ? input.SupplierId : null;
        if (newPassword != "") user.PasswordHash = hasher.HashPassword(user, newPassword);

        await db.SaveChangesAsync();
        return (await db.Users.AsNoTracking().Include(u => u.Supplier).FirstAsync(u => u.Id == user.Id), errors);
    }

    // Alle valutakurser, sorteret efter valuta.
    public async Task<List<ExchangeRate>> GetExchangeRatesAsync() =>
        (await db.ExchangeRates.AsNoTracking().ToListAsync()).OrderBy(r => r.Currency).ToList();

    // Retter en valutakurs. Nye beregninger bruger den nye kurs; gemte sammenligninger beholder deres tal.
    public async Task<List<string>> SaveExchangeRateAsync(ExchangeRate input)
    {
        if (input.RateToDKK <= 0) return ["The exchange rate must be greater than 0."];
        var rate = await db.ExchangeRates.FirstOrDefaultAsync(r => r.Id == input.Id);
        if (rate is null) return ["The exchange rate does not exist."];
        rate.RateToDKK = input.RateToDKK;
        await db.SaveChangesAsync();
        return [];
    }

    // Opretter eller retter en materialekategori.
    public async Task<(MaterialCategory? Saved, List<string> Errors)> SaveCategoryAsync(MaterialCategory input)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(input.Name)) errors.Add("The category needs a name.");
        if (input.KgPerFunctionalUnit <= 0) errors.Add("kg per functional unit must be greater than 0.");
        if (errors.Count > 0) return (null, errors);

        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == input.Id);
        if (category is null)
        {
            category = new MaterialCategory { Id = input.Id };
            db.Categories.Add(category);
        }
        category.Name = input.Name.Trim();
        category.FunctionalUnit = input.FunctionalUnit.Trim();
        category.KgPerFunctionalUnit = input.KgPerFunctionalUnit;
        await db.SaveChangesAsync();
        return (category, errors);
    }

    // Gemmer en kategoris tekniske krav: fjerner de slettede, retter eller tilføjer resten.
    public async Task<List<string>> SaveRequirementsAsync(Guid categoryId, List<TechnicalRequirement> requirements)
    {
        var errors = new List<string>();
        if (!await db.Categories.AnyAsync(c => c.Id == categoryId)) errors.Add("The category does not exist.");
        if (requirements.Any(r => string.IsNullOrWhiteSpace(r.Property))) errors.Add("Every requirement needs a property name.");
        if (errors.Count > 0) return errors.Distinct().ToList();

        var current = await db.TechnicalRequirements.Where(r => r.MaterialCategoryId == categoryId).ToListAsync();
        foreach (var old in current.Where(c => requirements.All(r => r.Id != c.Id)))
            db.TechnicalRequirements.Remove(old);

        foreach (var r in requirements)
        {
            var target = current.FirstOrDefault(c => c.Id == r.Id);
            if (target is null)
            {
                target = new TechnicalRequirement { Id = r.Id, MaterialCategoryId = categoryId };
                db.TechnicalRequirements.Add(target);
            }
            target.Property = r.Property.Trim();
            target.RequiredValue = r.RequiredValue;
            target.Unit = r.Unit.Trim();
        }
        await db.SaveChangesAsync();
        return errors;
    }

    // Kurserne som opslag fra valuta til DKK, fx "USD" → 6,78. DKK er altid 1.
    public async Task<Dictionary<string, decimal>> GetDkkPerCurrencyAsync()
    {
        var rates = await db.ExchangeRates.AsNoTracking().ToDictionaryAsync(r => r.Currency, r => r.RateToDKK);
        rates["DKK"] = 1;
        return rates;
    }
}
