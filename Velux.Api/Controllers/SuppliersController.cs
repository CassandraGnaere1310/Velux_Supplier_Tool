using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Velux.Api.Services;
using Velux.Shared.Model;

namespace Velux.Api.Controllers;

// Endpoints til leverandører og materialer.
// En Supplier Representative kan kun se og ændre sin egen leverandør; ellers svares 403 Forbidden.
[ApiController]
[Route("api")]
[Authorize]
public class SuppliersController(SupplierService service) : ControllerBase
{
    // Leverandørerne. En Supplier Representative får kun sin egen.
    [HttpGet("suppliers")]
    public Task<List<Supplier>> GetSuppliers() => service.GetSuppliersAsync(User.OwnSupplierId());

    // Registrerer en leverandør.
    [HttpPost("suppliers"), Authorize(Roles = UserRoles.CanRegisterSuppliers)]
    public async Task<IActionResult> SaveSupplier(Supplier supplier)
    {
        var (saved, errors) = await service.SaveSupplierAsync(supplier);
        return saved is null ? BadRequest(errors) : Ok(saved);
    }

    // Alle kategorier med tekniske krav.
    [HttpGet("categories")]
    public Task<List<MaterialCategory>> GetCategories() => service.GetCategoriesAsync();

    // En leverandørs materialer.
    [HttpGet("suppliers/{supplierId:guid}/alternatives")]
    public async Task<ActionResult<List<MaterialAlternative>>> GetSupplierAlternatives(Guid supplierId)
    {
        if (!User.CanAccessSupplier(supplierId)) return Forbid();
        return await service.GetSupplierAlternativesAsync(supplierId);
    }

    // Alle materialer i en kategori. Kun VELUX-medarbejdere, fordi listen indeholder alle leverandørers priser.
    [HttpGet("categories/{categoryId:guid}/alternatives"), Authorize(Roles = UserRoles.VeluxStaff)]
    public Task<List<MaterialAlternative>> GetCategoryAlternatives(Guid categoryId) =>
        service.GetCategoryAlternativesAsync(categoryId);

    // Gemmer et materiale med nye priser, CO₂e-data og tekniske værdier.
    [HttpPost("alternatives"), Authorize(Roles = UserRoles.CanEnterData)]
    public async Task<IActionResult> SaveAlternative(MaterialAlternative alternative)
    {
        if (!User.CanAccessSupplier(alternative.SupplierId)) return Forbid();
        var (saved, errors) = await service.SaveAlternativeAsync(alternative);
        return saved is null ? BadRequest(errors) : Ok(saved);
    }
}
