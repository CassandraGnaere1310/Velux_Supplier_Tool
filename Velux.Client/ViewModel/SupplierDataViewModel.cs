using CommunityToolkit.Mvvm.ComponentModel;
using Velux.Client.Model;
using Velux.Shared.Model;

namespace Velux.Client.ViewModel;

// Siden "Supplier data": leverandører, materialer, priser, CO₂e-data og dokumenter.
public partial class SupplierDataViewModel(ISupplierModel model) : ViewModelBase
{
    [ObservableProperty] private List<Supplier> suppliers = new();
    [ObservableProperty] private List<MaterialCategory> categories = new();
    [ObservableProperty] private Guid? selectedSupplierId;
    [ObservableProperty] private List<MaterialAlternative> alternatives = new();
    [ObservableProperty] private MaterialAlternative? selectedAlternative;
    [ObservableProperty] private Supplier? newSupplier;

    // Den dokumenttype, brugeren vælger ved upload (UC2 trin 3).
    [ObservableProperty] private string selectedDocumentType = "EPD";

    // True, når formularen retter en eksisterende leverandør i stedet for at oprette en ny.
    public bool IsEditingSupplier => NewSupplier is { } s && Suppliers.Any(x => x.Id == s.Id);


    // Felterne i formularen.
    [ObservableProperty] private decimal co2eValue;
    [ObservableProperty] private string co2eUnit = CO2eData.PerKg;
    [ObservableProperty] private decimal price;
    [ObservableProperty] private string currency = "USD";
    [ObservableProperty] private DateOnly priceValidFrom = DateOnly.FromDateTime(DateTime.Today);
    [ObservableProperty] private List<TechnicalSpecification> specifications = new();

    // Den nyeste CO₂e-version, uanset status. Viser leverandøren, om den er godkendt eller afvist.
    public CO2eData? LatestData => SelectedAlternative?.NewestCO2eData();

    // Ældre og kommende priser, vist under den gældende pris.
    public List<Price> OtherPrices =>
        SelectedAlternative?.Prices.Where(p => p != SelectedAlternative.CurrentPrice()).OrderByDescending(p => p.ValidFrom).ToList() ?? new();

    // Henter leverandører og kategorier, når siden åbnes.
    public Task LoadSuppliersAsync() => RunAsync(async () =>
    {
        Suppliers = await model.GetSuppliersAsync();
        Categories = await model.GetCategoriesAsync();
    });

    // Viser en leverandørs materialer.
    public Task SelectSupplierAsync(Guid supplierId) => RunAsync(async () =>
    {
        SelectedSupplierId = supplierId;
        SelectedAlternative = null;
        Alternatives = await model.GetSupplierAlternativesAsync(supplierId);
    });

    // Viser et materiale i formularen.
    public void SelectMaterial(Guid alternativeId)
    {
        ClearMessages();
        SelectedAlternative = Alternatives.FirstOrDefault(a => a.Id == alternativeId);
        FillForm();
    }

    // Starter et nyt, tomt materiale.
    public void NewMaterial()
    {
        if (SelectedSupplierId is not Guid supplierId) return;
        ClearMessages();
        SelectedAlternative = new MaterialAlternative
        {
            SupplierId = supplierId,
            MaterialCategoryId = Categories.FirstOrDefault()?.Id ?? Guid.Empty
        };
        FillForm();
    }

    // Skifter kategori. Felterne til tekniske værdier følger kategoriens krav.
    public void SelectCategory(Guid categoryId)
    {
        if (SelectedAlternative is null) return;
        SelectedAlternative.MaterialCategoryId = categoryId;
        Specifications = SpecificationsFor(SelectedAlternative);
    }

    // Gemmer materialet. Kun ændrede CO₂e-værdier og priser sendes som nye versioner.
    public Task SaveAsync() => RunAsync(async () =>
    {
        if (SelectedAlternative is not { } a) return;

        var input = new MaterialAlternative
        {
            Id = a.Id,
            Name = a.Name,
            SupplierId = a.SupplierId,
            MaterialCategoryId = a.MaterialCategoryId,
            CO2eData = a.CO2eData.ToList(),
            Prices = a.Prices.ToList(),
            TechnicalSpecifications = Specifications.Where(s => s.Value is not null).ToList()
        };

        // En ændret værdi sendes som en ny version. API'et sætter source type til Own number; Sustainability bekræfter den i review.
        var data = a.NewestCO2eData();
        var co2Changed = data is null || data.Status == CO2eData.Rejected || data.Value != Co2eValue || Co2eUnit != CO2eData.PerKg;
        if (co2Changed)
            input.CO2eData.Add(new CO2eData
            {
                MaterialAlternativeId = a.Id,
                Value = Co2eValue,
                InputUnit = Co2eUnit
            });

        var current = a.CurrentPrice();
        if (current is null || current.Amount != Price || current.Currency != Currency)
            input.Prices.Add(new Price
            {
                MaterialAlternativeId = a.Id,
                Amount = Price,
                Currency = Currency,
                ValidFrom = PriceValidFrom
            });

        var saved = await model.SaveMaterialAsync(input);
        Alternatives = await model.GetSupplierAlternativesAsync(saved.SupplierId);
        SelectedAlternative = Alternatives.FirstOrDefault(x => x.Id == saved.Id);
        FillForm();
        StatusMessage = co2Changed ? "Saved. The CO₂e value will be reviewed by VELUX." : "Saved.";
    });

    // Uploader et dokument til den nyeste CO₂e-værdi.
    public Task UploadDocumentAsync(Stream content, string fileName) => RunAsync(async () =>
    {
        if (SelectedAlternative is not { } a || LatestData is not { } data) return;
        var document = await model.UploadDocumentAsync(data.Id, content, fileName, SelectedDocumentType);
        Alternatives = await model.GetSupplierAlternativesAsync(a.SupplierId);
        SelectedAlternative = Alternatives.FirstOrDefault(x => x.Id == a.Id);
        StatusMessage = $"{document.FileName} was uploaded as {document.Type}.";
    });

    // Sletter et dokument.
    public Task DeleteDocumentAsync(Guid documentId) => RunAsync(async () =>
    {
        if (SelectedAlternative is not { } a) return;
        await model.DeleteDocumentAsync(documentId);
        Alternatives = await model.GetSupplierAlternativesAsync(a.SupplierId);
        SelectedAlternative = Alternatives.FirstOrDefault(x => x.Id == a.Id);
        StatusMessage = "The document was removed.";
    });

    // Registrering af en ny leverandør.
    public void StartNewSupplier()
    {
        ClearMessages();
        NewSupplier = new Supplier();
    }

    // Retter navn eller land på den valgte leverandør (FR2, UC3 2a-2b).
    // Kopien har samme Id, så API'et opdaterer leverandøren i stedet for at oprette en ny.
    public void StartEditSupplier()
    {
        ClearMessages();
        var s = Suppliers.FirstOrDefault(x => x.Id == SelectedSupplierId);
        if (s is not null) NewSupplier = new Supplier { Id = s.Id, Name = s.Name, Country = s.Country };
    }

    public void CancelNewSupplier() => NewSupplier = null;

    // Gemmer en ny eller rettet leverandør.
    public Task RegisterSupplierAsync() => RunAsync(async () =>
    {
        if (NewSupplier is null) return;
        var editing = IsEditingSupplier;
        var saved = await model.SaveSupplierAsync(NewSupplier);
        NewSupplier = null;
        Suppliers = await model.GetSuppliersAsync();
        SelectedSupplierId = saved.Id;
        SelectedAlternative = null;
        Alternatives = editing ? await model.GetSupplierAlternativesAsync(saved.Id) : new();
        StatusMessage = editing ? $"{saved.Name} was updated." : $"{saved.Name} was registered.";
    });

    // Fylder formularen med materialets nyeste værdier.
    private void FillForm()
    {
        var a = SelectedAlternative;
        var data = a?.NewestCO2eData();
        Co2eValue = data?.Value ?? 0;
        Co2eUnit = CO2eData.PerKg;

        var price = a?.CurrentPrice();
        Price = price?.Amount ?? 0;
        Currency = price?.Currency ?? "USD";
        PriceValidFrom = DateOnly.FromDateTime(DateTime.Today);
        OnPropertyChanged(nameof(OtherPrices));

        Specifications = SpecificationsFor(a);
    }

    // Ét felt pr. teknisk krav i kategorien, med materialets værdi hvis den findes.
    private List<TechnicalSpecification> SpecificationsFor(MaterialAlternative? a)
    {
        if (a is null) return new List<TechnicalSpecification>();
        var requirements = Categories.FirstOrDefault(c => c.Id == a.MaterialCategoryId)?.Requirements
                           ?? new List<TechnicalRequirement>();
        return requirements
            .Select(r => a.TechnicalSpecifications.FirstOrDefault(s => string.Equals(s.Property, r.Property, StringComparison.OrdinalIgnoreCase))
                         ?? new TechnicalSpecification { MaterialAlternativeId = a.Id, Property = r.Property, Unit = r.Unit })
            .ToList();
    }
}
