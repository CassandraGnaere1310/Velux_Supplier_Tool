using Microsoft.EntityFrameworkCore;
using Velux.Api.Data;
using Velux.Shared.Model;

namespace Velux.Api.Services;

// Upload, download og sletning af dokumenter. Et dokument hører til én CO₂e-værdi.
public class DocumentService(AppDbContext db, IWebHostEnvironment env)
{
    // Største tilladte fil: 20 MB.
    public const long MaxFileSize = 20 * 1024 * 1024;

    // Filerne ligger i mappen Velux.Api/Documents.
    private string Folder => Path.Combine(env.ContentRootPath, "Documents");
    public string PathOf(Document document) => Path.Combine(Folder, document.StoredFileName);

    // Hvilken leverandør ejer CO₂e-værdien? Bruges til at tjekke adgang.
    public async Task<Guid?> GetSupplierIdForCO2eDataAsync(Guid co2eDataId) =>
        await db.CO2eData.Where(d => d.Id == co2eDataId)
            .Join(db.Alternatives, d => d.MaterialAlternativeId, a => a.Id, (d, a) => (Guid?)a.SupplierId)
            .FirstOrDefaultAsync();

    // Gemmer filen på disken og opretter dokumentet i databasen.
    public async Task<Document> UploadAsync(Guid co2eDataId, Stream content, string fileName, string type)
    {
        var document = new Document
        {
            FileName = Path.GetFileName(fileName),
            Type = type,
            CO2eDataId = co2eDataId
        };
        Directory.CreateDirectory(Folder);
        await using (var file = File.Create(PathOf(document)))
            await content.CopyToAsync(file);

        db.Documents.Add(document);
        await db.SaveChangesAsync();
        return document;
    }

    // Finder et dokument og den leverandør, det hører til.
    public async Task<(Document Document, Guid SupplierId)?> GetDocumentAsync(Guid documentId)
    {
        var document = await db.Documents.AsNoTracking().FirstOrDefaultAsync(d => d.Id == documentId);
        if (document is null) return null;
        var supplierId = await GetSupplierIdForCO2eDataAsync(document.CO2eDataId);
        return supplierId is Guid id ? (document, id) : null;
    }

    // Sletter et dokument. Er det værdiens sidste dokument, kan den ikke længere være Verified.
    public async Task DeleteAsync(Guid documentId)
    {
        var document = await db.Documents.FirstAsync(d => d.Id == documentId);
        var data = await db.CO2eData.Include(d => d.Documents).FirstAsync(d => d.Id == document.CO2eDataId);
        if (data.SourceType == CO2eData.Verified && data.Documents.Count == 1)
            data.SourceType = CO2eData.OwnNumber;

        db.Documents.Remove(document);
        await db.SaveChangesAsync();
        if (File.Exists(PathOf(document))) File.Delete(PathOf(document));
    }
}
