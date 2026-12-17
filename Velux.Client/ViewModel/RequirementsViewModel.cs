using CommunityToolkit.Mvvm.ComponentModel;
using Velux.Client.Model;
using Velux.Shared.Model;

namespace Velux.Client.ViewModel;

// Siden "Technical requirements".
public partial class RequirementsViewModel(ISupplierModel model, IAdministrationModel administration) : ViewModelBase
{
    [ObservableProperty] private List<MaterialCategory> categories = new();
    [ObservableProperty] private Guid? selectedCategoryId;
    [ObservableProperty] private List<TechnicalRequirement> requirements = new();

    public Task LoadAsync() => RunAsync(async () =>
    {
        Categories = await model.GetCategoriesAsync();
        if (SelectedCategoryId is null && Categories.FirstOrDefault() is { } first) SelectCategory(first.Id);
        else if (SelectedCategoryId is Guid id) SelectCategory(id);
    });

    // Viser en kategoris krav. Der arbejdes på en kopi, så intet ændres, før der trykkes Save.
    public void SelectCategory(Guid categoryId)
    {
        SelectedCategoryId = categoryId;
        Requirements = Categories.FirstOrDefault(c => c.Id == categoryId)?.Requirements
            .Select(r => new TechnicalRequirement
            {
                Id = r.Id, Property = r.Property,
                RequiredValue = r.RequiredValue, Unit = r.Unit, MaterialCategoryId = r.MaterialCategoryId
            }).ToList() ?? new();
    }

    // Tilføjer eller fjerner et krav i listen.
    public void AddRequirement()
    {
        if (SelectedCategoryId is not Guid id) return;
        Requirements.Add(new TechnicalRequirement { MaterialCategoryId = id });
        OnPropertyChanged(nameof(Requirements));
    }

    public void RemoveRequirement(Guid requirementId)
    {
        Requirements.RemoveAll(r => r.Id == requirementId);
        OnPropertyChanged(nameof(Requirements));
    }

    // Gemmer alle krav for kategorien.
    public Task SaveAsync() => RunAsync(async () =>
    {
        if (SelectedCategoryId is not Guid id) return;
        await administration.SaveRequirementsAsync(id, Requirements);
        Categories = await model.GetCategoriesAsync();
        SelectCategory(id);
        StatusMessage = "The technical requirements were saved.";
    });
}
