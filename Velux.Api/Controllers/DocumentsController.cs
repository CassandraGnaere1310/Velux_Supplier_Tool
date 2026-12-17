using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Velux.Api.Services;
using Velux.Shared.Model;

namespace Velux.Api.Controllers;

// Endpoints til dokumenter. En leverandør kan kun se og ændre sine egne dokumenter.
[ApiController]
[Authorize]
public class DocumentsController(DocumentService documents) : ControllerBase
{
    // Uploader et dokument til en gemt CO₂e-værdi. Brugeren vælger typen (EPD, LCA eller PCF).
    [HttpPost("api/co2e-data/{co2eDataId:guid}/documents"), Authorize(Roles = UserRoles.CanEnterData)]
    [RequestSizeLimit(DocumentService.MaxFileSize)]
    public async Task<ActionResult<Document>> Upload(Guid co2eDataId, IFormFile file, [FromQuery] string type = "EPD")
    {
        var supplierId = await documents.GetSupplierIdForCO2eDataAsync(co2eDataId);
        if (supplierId is null) return NotFound(new[] { "Save the CO₂e data before uploading documents." });
        if (!User.CanAccessSupplier(supplierId.Value)) return Forbid();
        if (file.Length == 0) return BadRequest(new[] { "The file is empty." });
        if (!Document.Types.Contains(type)) return BadRequest(new[] { "The document type must be EPD, LCA or PCF." });

        await using var stream = file.OpenReadStream();
        return await documents.UploadAsync(co2eDataId, stream, file.FileName, type);
    }

    // Henter et dokument, så det kan åbnes.
    [HttpGet("api/documents/{documentId:guid}")]
    public async Task<IActionResult> Download(Guid documentId)
    {
        var found = await documents.GetDocumentAsync(documentId);
        if (found is not { } f || !System.IO.File.Exists(documents.PathOf(f.Document))) return NotFound();
        if (!User.CanAccessSupplier(f.SupplierId)) return Forbid();
        return PhysicalFile(documents.PathOf(f.Document), "application/octet-stream", f.Document.FileName);
    }

    // Sletter et dokument.
    [HttpDelete("api/documents/{documentId:guid}"), Authorize(Roles = UserRoles.CanEnterData)]
    public async Task<IActionResult> Delete(Guid documentId)
    {
        var found = await documents.GetDocumentAsync(documentId);
        if (found is not { } f) return NotFound();
        if (!User.CanAccessSupplier(f.SupplierId)) return Forbid();
        await documents.DeleteAsync(documentId);
        return NoContent();
    }
}
