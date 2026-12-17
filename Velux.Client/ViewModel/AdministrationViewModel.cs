using CommunityToolkit.Mvvm.ComponentModel;
using Velux.Client.Model;
using Velux.Shared.Model;

namespace Velux.Client.ViewModel;

// Siden "Administration": brugere, valutakurser og kategorier.
public partial class AdministrationViewModel(ISupplierModel model, IAdministrationModel administration) : ViewModelBase
{
    [ObservableProperty] private List<User> users = new();
    [ObservableProperty] private List<Supplier> suppliers = new();
    [ObservableProperty] private SaveUserRequest? editingUser;
    [ObservableProperty] private List<ExchangeRate> exchangeRates = new();
    [ObservableProperty] private List<MaterialCategory> categories = new();
    [ObservableProperty] private MaterialCategory? editingCategory;

    public Task LoadAsync() => RunAsync(async () =>
    {
        Users = await administration.GetUsersAsync();
        Suppliers = await model.GetSuppliersAsync();
        ExchangeRates = await administration.GetExchangeRatesAsync();
        Categories = await model.GetCategoriesAsync();
    });

    // Brugere.
    public void NewUser()
    {
        ClearMessages();
        EditingUser = new SaveUserRequest();
    }

    public void SelectUser(Guid userId)
    {
        ClearMessages();
        if (Users.FirstOrDefault(u => u.Id == userId) is not { } u) return;
        EditingUser = new SaveUserRequest
        {
            Id = u.Id, Name = u.Name, Email = u.Email, Role = u.Role, IsActive = u.IsActive, SupplierId = u.SupplierId
        };
    }

    public void CancelUser() => EditingUser = null;

    public Task SaveUserAsync() => RunAsync(async () =>
    {
        if (EditingUser is null) return;
        var saved = await administration.SaveUserAsync(EditingUser);
        EditingUser = null;
        Users = await administration.GetUsersAsync();
        StatusMessage = $"{saved.Name} was saved.";
    });

    // Gemmer en valutakurs.
    public Task SaveExchangeRateAsync(Guid id) => RunAsync(async () =>
    {
        if (ExchangeRates.FirstOrDefault(r => r.Id == id) is not { } rate) return;
        await administration.SaveExchangeRateAsync(rate);
        ExchangeRates = await administration.GetExchangeRatesAsync();
        StatusMessage = $"The {rate.Currency} → DKK rate was updated.";
    });

    // Kategorier.
    public void NewCategory()
    {
        ClearMessages();
        EditingCategory = new MaterialCategory();
    }

    public void SelectCategory(Guid id)
    {
        ClearMessages();
        if (Categories.FirstOrDefault(c => c.Id == id) is not { } c) return;
        EditingCategory = new MaterialCategory { Id = c.Id, Name = c.Name, FunctionalUnit = c.FunctionalUnit, KgPerFunctionalUnit = c.KgPerFunctionalUnit };
    }

    public void CancelCategory() => EditingCategory = null;

    public Task SaveCategoryAsync() => RunAsync(async () =>
    {
        if (EditingCategory is null) return;
        var saved = await administration.SaveCategoryAsync(EditingCategory);
        EditingCategory = null;
        Categories = await model.GetCategoriesAsync();
        StatusMessage = $"{saved.Name} was saved.";
    });
}
