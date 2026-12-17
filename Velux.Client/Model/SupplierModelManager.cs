using Velux.Shared.Model;

namespace Velux.Client.Model;

// Implementerer ISupplierModel ved at kalde API'et. Hver metode svarer til ét endpoint.
public class SupplierModelManager(HttpClient httpClient) : ISupplierModel
{
    public Task<List<MaterialAlternative>> GetSupplierAlternativesAsync(Guid supplierId) =>
        httpClient.GetOrThrowAsync<List<MaterialAlternative>>($"api/suppliers/{supplierId}/alternatives");

    public Task<List<MaterialAlternative>> GetCategoryAlternativesAsync(Guid categoryId) =>
        httpClient.GetOrThrowAsync<List<MaterialAlternative>>($"api/categories/{categoryId}/alternatives");

    public Task<MaterialAlternative> SaveMaterialAsync(MaterialAlternative alternative) =>
        httpClient.SendOrThrowAsync<MaterialAlternative>(HttpMethod.Post, "api/alternatives", alternative);

    public Task<Document> UploadDocumentAsync(Guid co2eDataId, Stream content, string fileName, string type) =>
        httpClient.PostFileOrThrowAsync<Document>($"api/co2e-data/{co2eDataId}/documents?type={Uri.EscapeDataString(type)}", content, fileName);

    public Task<Comparison> CalculateAsync(Comparison comparison) =>
        httpClient.SendOrThrowAsync<Comparison>(HttpMethod.Post, "api/comparisons/calculate", comparison);

    public Task<Comparison> SaveComparisonAsync(Comparison comparison) =>
        httpClient.SendOrThrowAsync<Comparison>(HttpMethod.Post, "api/comparisons", comparison);

    public Task<Comparison> GetComparisonAsync(Guid comparisonId) =>
        httpClient.GetOrThrowAsync<Comparison>($"api/comparisons/{comparisonId}");

    public Task<List<Supplier>> GetSuppliersAsync() => httpClient.GetOrThrowAsync<List<Supplier>>("api/suppliers");
    public Task<List<MaterialCategory>> GetCategoriesAsync() => httpClient.GetOrThrowAsync<List<MaterialCategory>>("api/categories");
    public Task<List<Comparison>> GetComparisonsAsync() => httpClient.GetOrThrowAsync<List<Comparison>>("api/comparisons");

    public Task<Supplier> SaveSupplierAsync(Supplier supplier) =>
        httpClient.SendOrThrowAsync<Supplier>(HttpMethod.Post, "api/suppliers", supplier);

    public Task<List<ReviewItem>> GetReviewItemsAsync() => httpClient.GetOrThrowAsync<List<ReviewItem>>("api/reviews");

    public Task ReviewAsync(Guid co2eDataId, ReviewDecision decision) =>
        httpClient.SendOrThrowAsync(HttpMethod.Post, $"api/reviews/{co2eDataId}", decision);

    // Henter et dokument. Filnavnet læses fra svarets header.
    public async Task<(byte[] Content, string FileName)> DownloadDocumentAsync(Guid documentId)
    {
        var response = await httpClient.GetAsync($"api/documents/{documentId}");
        await response.EnsureSuccessOrThrowAsync();
        var name = response.Content.Headers.ContentDisposition?.FileNameStar
                   ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"') ?? "document";
        return (await response.Content.ReadAsByteArrayAsync(), name);
    }

    public async Task DeleteDocumentAsync(Guid documentId)
    {
        var response = await httpClient.DeleteAsync($"api/documents/{documentId}");
        await response.EnsureSuccessOrThrowAsync();
    }
}
