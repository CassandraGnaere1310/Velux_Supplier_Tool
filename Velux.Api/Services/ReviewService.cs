using Microsoft.EntityFrameworkCore;
using Velux.Api.Data;
using Velux.Shared.Model;

namespace Velux.Api.Services;

// Sustainability godkender eller afviser indsendt CO₂e-data.
// Systemet tjekker ikke systemgrænsen; Sustainability tjekker A1–A3 i dokumentet.
public class ReviewService(AppDbContext db)
{
    // Alle værdier med status Submitted, ældste først.
    public async Task<List<ReviewItem>> GetSubmittedAsync()
    {
        var alternatives = await db.Alternatives.AsNoTracking().AsSplitQuery()
            .Include(a => a.Supplier)
            .Include(a => a.CO2eData).ThenInclude(d => d.Documents)
            .Where(a => a.CO2eData.Any(d => d.Status == CO2eData.Submitted))
            .ToListAsync();

        return alternatives
            .SelectMany(a => a.CO2eData.Where(d => d.Status == CO2eData.Submitted).Select(d => new ReviewItem
            {
                Data = d,
                AlternativeId = a.Id,
                AlternativeName = a.Name,
                SupplierName = a.Supplier?.Name ?? "",
                CurrentApprovedValue = a.CurrentCO2eData()?.Value
            }))
            .OrderBy(i => i.Data.SubmittedDate)
            .ToList();
    }

    // Gemmer beslutningen med reviewer og dato. Returnerer fejl, hvis beslutningen ikke er gyldig.
    public async Task<List<string>> ReviewAsync(Guid co2eDataId, ReviewDecision decision, Guid reviewerId)
    {
        var data = await db.CO2eData.Include(d => d.Documents).FirstOrDefaultAsync(d => d.Id == co2eDataId);
        if (data is null) return ["The data no longer exist."];
        if (data.Status != CO2eData.Submitted) return ["The data have already been reviewed."];
        if (!CO2eData.SourceTypes.Contains(decision.SourceType)) return ["Choose a source type."];
        if (!decision.Approve && string.IsNullOrWhiteSpace(decision.Comment)) return ["Write the reason for rejecting the data."];

        // "Verified document" kræver et uploadet dokument.
        if (decision.Approve && !CO2eData.CanBeVerified(decision.SourceType, data.Documents.Count > 0))
            return ["Data without an uploaded document cannot be marked Verified."];

        data.SourceType = decision.SourceType;
        data.Status = decision.Approve ? CO2eData.Approved : CO2eData.Rejected;
        data.RejectionReason = decision.Approve ? "" : decision.Comment.Trim();
        data.ReviewedByUserId = reviewerId;
        data.ReviewedDate = DateTimeOffset.Now;
        await db.SaveChangesAsync();
        return [];
    }
}
