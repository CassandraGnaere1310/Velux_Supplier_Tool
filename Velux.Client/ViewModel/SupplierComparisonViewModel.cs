using CommunityToolkit.Mvvm.ComponentModel;
using Velux.Client.Model;
using Velux.Shared.Model;

namespace Velux.Client.ViewModel;

// Siden "Compare suppliers".
// Hver gang brugeren ændrer noget, sendes sammenligningen til API'et og regnes igen.
public partial class SupplierComparisonViewModel(ISupplierModel model) : ViewModelBase
{
    [ObservableProperty] private Guid? selectedCategoryId;
    [ObservableProperty] private List<MaterialAlternative> availableAlternatives = new();
    [ObservableProperty] private Comparison? currentComparison;
    [ObservableProperty] private List<MaterialAlternative> comparableAlternatives = new();
    [ObservableProperty] private List<string> notComparable = new();
    [ObservableProperty] private decimal quantityTonnes = 5000;
    [ObservableProperty] private List<MaterialCategory> categories = new();
    [ObservableProperty] private List<Comparison> savedComparisons = new();

    // Er der resultater at vise?
    public bool IsCalculated => CurrentComparison?.Results.Any(r => r.TotalCO2e is not null) == true;

    public MaterialCategory? SelectedCategory => Categories.FirstOrDefault(c => c.Id == SelectedCategoryId);

    public ComparisonResult? Baseline => CurrentComparison?.Baseline;

    // Baseline først, derefter alternativerne sorteret efter laveste CO₂e.
    public List<ComparisonResult> RankedResults => CurrentComparison is null ? new() :
        CurrentComparison.Results
            .OrderBy(r => r.IsBaseline ? 0 : 1)
            .ThenBy(r => r.TotalCO2e ?? decimal.MaxValue)
            .ToList();

    // Baselines er alternativer med source type Industry average.
    public List<MaterialAlternative> Baselines => ComparableAlternatives.Where(IsBaselineOption).ToList();

    // Alternativer, som brugeren har slået fra.
    public List<MaterialAlternative> ExcludedAlternatives =>
        ComparableAlternatives.Where(a => !IsBaselineOption(a) && !IsIncluded(a.Id)).ToList();

    private static bool IsBaselineOption(MaterialAlternative a) =>
        a.CurrentCO2eData()?.SourceType == CO2eData.IndustryAverage;

    public bool IsIncluded(Guid alternativeId) =>
        CurrentComparison?.Results.Any(r => r.MaterialAlternativeId == alternativeId) == true;

    // Navn og leverandør til tabellen.
    public string NameOf(ComparisonResult result) =>
        result.MaterialAlternative?.Name ?? AvailableAlternatives.FirstOrDefault(a => a.Id == result.MaterialAlternativeId)?.Name ?? "";

    public string SupplierOf(ComparisonResult result) =>
        result.MaterialAlternative?.Supplier?.Name ?? AvailableAlternatives.FirstOrDefault(a => a.Id == result.MaterialAlternativeId)?.Supplier?.Name ?? "";

    // Henter kategorier og gemte sammenligninger, når siden åbnes.
    public Task LoadAsync() => RunAsync(async () =>
    {
        Categories = await model.GetCategoriesAsync();
        SavedComparisons = await model.GetComparisonsAsync();
    });

    // Vælger en kategori og starter en ny sammenligning med alle alternativer.
    public async Task SelectCategoryAsync(Guid categoryId)
    {
        await RunAsync(async () =>
        {
            SelectedCategoryId = categoryId;
            AvailableAlternatives = await model.GetCategoryAlternativesAsync(categoryId);
        });

        FindComparable();
        CurrentComparison = new Comparison { Name = "New comparison", QuantityTonnes = QuantityTonnes };

        // EU-forbrugsmixet (det højeste industrigennemsnit) er standard-baseline.
        var baseline = Baselines.OrderByDescending(a => a.CurrentCO2eData()!.Value).FirstOrDefault()
                       ?? ComparableAlternatives.FirstOrDefault();
        if (baseline is null) return;

        AddAlternative(baseline.Id);
        foreach (var a in ComparableAlternatives.Where(a => !IsBaselineOption(a))) AddAlternative(a.Id);
        await CalculateAsync();
    }

    // Slår et alternativ til eller fra. Baseline kan ikke slås fra.
    public async Task ToggleAlternativeAsync(Guid alternativeId)
    {
        if (CurrentComparison is null) return;
        if (AvailableAlternatives.FirstOrDefault(a => a.Id == alternativeId) is { } alternative && IsBaselineOption(alternative)) return;
        var result = CurrentComparison.Results.FirstOrDefault(r => r.MaterialAlternativeId == alternativeId);
        if (result is null) AddAlternative(alternativeId);
        else if (!result.IsBaseline) CurrentComparison.RemoveResult(result.Id);
        await CalculateAsync();
    }

    // Skifter baseline.
    public async Task SelectBaselineAsync(Guid alternativeId)
    {
        if (CurrentComparison is null || Baseline is not { } old || old.MaterialAlternativeId == alternativeId) return;
        if (AvailableAlternatives.FirstOrDefault(a => a.Id == alternativeId) is not { } alternative || !IsBaselineOption(alternative)) return;

        // Baselines kan byttes, men sammenlignes aldrig som alternativer.
        AddAlternative(alternativeId);
        CurrentComparison.SelectBaseline(CurrentComparison.Results.First(r => r.MaterialAlternativeId == alternativeId).Id);
        CurrentComparison.RemoveResult(old.Id);
        await CalculateAsync();
    }

    // Ændrer mængden og regner igen.
    public async Task SetQuantityAsync(decimal tonnes)
    {
        QuantityTonnes = tonnes;
        if (CurrentComparison is null) return;
        CurrentComparison.QuantityTonnes = tonnes;
        await CalculateAsync();
    }

    private void AddAlternative(Guid alternativeId)
    {
        if (CurrentComparison is null || IsIncluded(alternativeId)) return;
        var alternative = AvailableAlternatives.FirstOrDefault(a => a.Id == alternativeId);
        if (alternative is null) return;
        CurrentComparison.AddResult(new ComparisonResult { MaterialAlternativeId = alternativeId, MaterialAlternative = alternative });
    }

    // Sender sammenligningen til API'et og viser resultatet.
    public Task CalculateAsync() => RunAsync(async () =>
    {
        if (CurrentComparison is null) return;
        if (CurrentComparison.Results.Count < 2)
        {
            // UC6 3c/3d: fejlbesked, og det forrige resultat bliver stående.
            ErrorMessage = "Select at least one alternative besides the baseline.";
            return;
        }
        CurrentComparison = await model.CalculateAsync(CurrentComparison);
        OnPropertyChanged(nameof(RankedResults));
        OnPropertyChanged(nameof(ExcludedAlternatives));
    });

    // Gemmer sammenligningen.
    public Task SaveAsync() => RunAsync(async () =>
    {
        if (CurrentComparison is null) return;
        CurrentComparison = await model.SaveComparisonAsync(CurrentComparison);
        SavedComparisons = await model.GetComparisonsAsync();
        StatusMessage = "The comparison was saved.";
    });

    // Åbner en gemt sammenligning og viser de gemte tal. Intet regnes om.
    public async Task OpenSavedAsync(Guid comparisonId)
    {
        await RunAsync(async () =>
        {
            var comparison = await model.GetComparisonAsync(comparisonId);
            var categoryId = comparison.Results.Select(r => r.MaterialAlternative?.MaterialCategoryId).FirstOrDefault(id => id is not null);
            if (categoryId is Guid id)
            {
                SelectedCategoryId = id;
                AvailableAlternatives = await model.GetCategoryAlternativesAsync(id);
            }
            QuantityTonnes = comparison.QuantityTonnes;
            CurrentComparison = comparison;
        });
        FindComparable();
        OnPropertyChanged(nameof(RankedResults));
        OnPropertyChanged(nameof(ExcludedAlternatives));
    }

    // Laver CSV-teksten til eksport.
    public string? ExportCsv() => IsCalculated && CurrentComparison is not null ? ComparisonCsv.Build(CurrentComparison) : null;

    // Et alternativ uden godkendte CO₂e-data vises som "not comparable" med grunden.
    private void FindComparable()
    {
        ComparableAlternatives = AvailableAlternatives.Where(a => a.CurrentCO2eData() is not null).ToList();
        NotComparable = AvailableAlternatives.Where(a => a.CurrentCO2eData() is null)
            .Select(a => $"{a.Name}: no approved CO₂e data").ToList();
    }

    // Opdaterer de afledte properties, når deres grundlag ændres.
    partial void OnCurrentComparisonChanged(Comparison? value) => OnPropertyChanged(nameof(IsCalculated));
    partial void OnCategoriesChanged(List<MaterialCategory> value) => OnPropertyChanged(nameof(SelectedCategory));
    partial void OnSelectedCategoryIdChanged(Guid? value) => OnPropertyChanged(nameof(SelectedCategory));
}
