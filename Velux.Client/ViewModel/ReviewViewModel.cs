using CommunityToolkit.Mvvm.ComponentModel;
using Velux.Client.Model;
using Velux.Shared.Model;

namespace Velux.Client.ViewModel;

// Siden "Review CO₂e data".
public partial class ReviewViewModel(ISupplierModel model) : ViewModelBase
{
    [ObservableProperty] private List<ReviewItem> items = new();
    [ObservableProperty] private ReviewItem? selectedItem;
    [ObservableProperty] private ReviewDecision decision = new();

    // Kommentaren. Kræves ved afvisning.
    public string Comment
    {
        get => Decision.Comment;
        set => Decision.Comment = value;
    }

    public bool HasDocument => SelectedItem?.Data.Documents.Count > 0;

    // De source types, der må vælges. "Verified document" kun, hvis der er et dokument.
    public IEnumerable<string> AllowedSourceTypes =>
        CO2eData.SourceTypes.Where(t => CO2eData.CanBeVerified(t, HasDocument));

    // Henter alt, der venter på review.
    public Task LoadAsync() => RunAsync(async () =>
    {
        Items = await model.GetReviewItemsAsync();
        SelectedItem = null;
    });

    // Viser én indsendt værdi.
    public void SelectItem(Guid co2eDataId)
    {
        ClearMessages();
        SelectedItem = Items.FirstOrDefault(i => i.Data.Id == co2eDataId);
        var sourceType = SelectedItem?.Data.SourceType ?? CO2eData.OwnNumber;
        Decision = new ReviewDecision { SourceType = AllowedSourceTypes.Contains(sourceType) ? sourceType : CO2eData.OwnNumber };
    }

    public void SelectSourceType(string sourceType) => Decision.SourceType = sourceType;

    // Godkender eller afviser den valgte værdi.
    public Task ApproveAsync() => DecideAsync(approve: true);
    public Task RejectAsync() => DecideAsync(approve: false);

    // Henter dokumentet, så det kan åbnes.
    public Task<(byte[] Content, string FileName)> DownloadDocumentAsync(Guid documentId) => model.DownloadDocumentAsync(documentId);

    private Task DecideAsync(bool approve) => RunAsync(async () =>
    {
        if (SelectedItem is null) return;
        Decision.Approve = approve;
        var name = SelectedItem.AlternativeName;
        await model.ReviewAsync(SelectedItem.Data.Id, Decision);
        Items = await model.GetReviewItemsAsync();
        SelectedItem = null;
        StatusMessage = approve ? $"The data for {name} were approved as {Decision.SourceType}." : $"The data for {name} were rejected.";
    });

    partial void OnSelectedItemChanged(ReviewItem? value)
    {
        OnPropertyChanged(nameof(HasDocument));
        OnPropertyChanged(nameof(AllowedSourceTypes));
    }
}
