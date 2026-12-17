using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Velux.Api.Services;
using Velux.Shared.Model;

namespace Velux.Api.Controllers;

// Endpoints til at sammenligne, gemme og åbne sammenligninger.
// Kun Procurement og Sustainability har adgang.
[ApiController]
[Route("api/comparisons")]
[Authorize(Roles = UserRoles.CanCompare)]
public class ComparisonsController(ComparisonService service) : ControllerBase
{
    // Beregner en sammenligning uden at gemme den. Kaldes hver gang brugeren ændrer noget.
    [HttpPost("calculate")]
    public async Task<IActionResult> Calculate(Comparison comparison)
    {
        var (result, errors) = await service.CalculateAsync(comparison);
        return errors.Count > 0 ? BadRequest(errors) : Ok(result);
    }

    // Beregner og gemmer en sammenligning. Kun Procurement må gemme (UC8).
    [HttpPost, Authorize(Roles = UserRoles.CanSaveComparisons)]
    public async Task<IActionResult> Save(Comparison comparison)
    {
        var (saved, errors) = await service.SaveAsync(comparison, User.GetUserId());
        return saved is null ? BadRequest(errors) : Ok(saved);
    }

    // Listen over gemte sammenligninger.
    [HttpGet]
    public Task<List<Comparison>> GetAll() => service.GetAllAsync();

    // Åbner en gemt sammenligning med de gemte tal.
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Comparison>> Get(Guid id) =>
        await service.GetAsync(id) is { } comparison ? comparison : NotFound();
}
