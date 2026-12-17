using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Velux.Api.Services;
using Velux.Shared.Model;

namespace Velux.Api.Controllers;

// Endpoints til administration og tekniske krav.
// Hvert endpoint angiver, hvilke roller der må kalde det. Tjekket sker på serveren.
[ApiController]
[Route("api")]
[Authorize]
public class AdministrationController(AdministrationService service) : ControllerBase
{
    // Gemmer en kategoris tekniske krav. Kun Procurement.
    [HttpPut("categories/{categoryId:guid}/requirements"), Authorize(Roles = UserRoles.CanMaintainRequirements)]
    public async Task<IActionResult> SaveRequirements(Guid categoryId, List<TechnicalRequirement> requirements)
    {
        var errors = await service.SaveRequirementsAsync(categoryId, requirements);
        return errors.Count > 0 ? BadRequest(errors) : NoContent();
    }

    // Valutakurserne. Alle VELUX-medarbejdere må se dem.
    [HttpGet("exchange-rates"), Authorize(Roles = UserRoles.VeluxStaff)]
    public Task<List<ExchangeRate>> GetExchangeRates() => service.GetExchangeRatesAsync();

    // Retter en valutakurs. Kun administratoren.
    [HttpPut("exchange-rates/{id:guid}"), Authorize(Roles = UserRoles.Administrator)]
    public async Task<IActionResult> SaveExchangeRate(Guid id, ExchangeRate rate)
    {
        rate.Id = id;
        var errors = await service.SaveExchangeRateAsync(rate);
        return errors.Count > 0 ? BadRequest(errors) : NoContent();
    }

    // Opretter eller retter en kategori. Kun administratoren.
    [HttpPost("categories"), Authorize(Roles = UserRoles.Administrator)]
    public async Task<IActionResult> SaveCategory(MaterialCategory category)
    {
        var (saved, errors) = await service.SaveCategoryAsync(category);
        return saved is null ? BadRequest(errors) : Ok(saved);
    }

    // Alle brugere. Kun administratoren.
    [HttpGet("users"), Authorize(Roles = UserRoles.Administrator)]
    public Task<List<User>> GetUsers() => service.GetUsersAsync();

    // Opretter eller retter en bruger. Kun administratoren.
    [HttpPost("users"), Authorize(Roles = UserRoles.Administrator)]
    public async Task<IActionResult> SaveUser(SaveUserRequest request)
    {
        var (saved, errors) = await service.SaveUserAsync(request, User.GetUserId());
        return saved is null ? BadRequest(errors) : Ok(saved);
    }
}
