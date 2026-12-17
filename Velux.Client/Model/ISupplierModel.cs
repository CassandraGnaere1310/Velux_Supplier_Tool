using Velux.Shared.Model;

namespace Velux.Client.Model;

// Model-laget for leverandører, sammenligninger og review.
// ViewModels bruger kun dette interface, så det kan erstattes af en falsk model i tests.
public interface ISupplierModel
{
    // Materialer
    Task<List<MaterialAlternative>> GetSupplierAlternativesAsync(Guid supplierId);
    Task<List<MaterialAlternative>> GetCategoryAlternativesAsync(Guid categoryId);
    Task<MaterialAlternative> SaveMaterialAsync(MaterialAlternative alternative);
    Task<Document> UploadDocumentAsync(Guid co2eDataId, Stream content, string fileName, string type);

    // Sammenligninger
    Task<Comparison> CalculateAsync(Comparison comparison);
    Task<Comparison> SaveComparisonAsync(Comparison comparison);
    Task<Comparison> GetComparisonAsync(Guid comparisonId);


    // Leverandører, kategorier og gemte sammenligninger
    Task<List<Supplier>> GetSuppliersAsync();
    Task<List<MaterialCategory>> GetCategoriesAsync();
    Task<List<Comparison>> GetComparisonsAsync();

    Task<Supplier> SaveSupplierAsync(Supplier supplier);


    // Review og dokumenter
    Task<List<ReviewItem>> GetReviewItemsAsync();
    Task ReviewAsync(Guid co2eDataId, ReviewDecision decision);
    Task<(byte[] Content, string FileName)> DownloadDocumentAsync(Guid documentId);
    Task DeleteDocumentAsync(Guid documentId);
}
