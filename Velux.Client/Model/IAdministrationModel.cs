using Velux.Shared.Model;

namespace Velux.Client.Model;

// Model-laget for administration og tekniske krav.
public interface IAdministrationModel
{
    Task SaveRequirementsAsync(Guid categoryId, List<TechnicalRequirement> requirements);
    Task<List<ExchangeRate>> GetExchangeRatesAsync();
    Task SaveExchangeRateAsync(ExchangeRate rate);
    Task<MaterialCategory> SaveCategoryAsync(MaterialCategory category);
    Task<List<User>> GetUsersAsync();
    Task<User> SaveUserAsync(SaveUserRequest request);
}

// Implementerer IAdministrationModel ved at kalde API'et.
public class AdministrationModelManager(HttpClient httpClient) : IAdministrationModel
{
    public Task SaveRequirementsAsync(Guid categoryId, List<TechnicalRequirement> requirements) =>
        httpClient.SendOrThrowAsync(HttpMethod.Put, $"api/categories/{categoryId}/requirements", requirements);

    public Task<List<ExchangeRate>> GetExchangeRatesAsync() =>
        httpClient.GetOrThrowAsync<List<ExchangeRate>>("api/exchange-rates");

    public Task SaveExchangeRateAsync(ExchangeRate rate) =>
        httpClient.SendOrThrowAsync(HttpMethod.Put, $"api/exchange-rates/{rate.Id}", rate);

    public Task<MaterialCategory> SaveCategoryAsync(MaterialCategory category) =>
        httpClient.SendOrThrowAsync<MaterialCategory>(HttpMethod.Post, "api/categories", category);

    public Task<List<User>> GetUsersAsync() => httpClient.GetOrThrowAsync<List<User>>("api/users");

    public Task<User> SaveUserAsync(SaveUserRequest request) =>
        httpClient.SendOrThrowAsync<User>(HttpMethod.Post, "api/users", request);
}
