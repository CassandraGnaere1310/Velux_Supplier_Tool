using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Velux.Api.Services;
using Velux.Shared.Model;

namespace Velux.Api.Controllers;

// Endpoints til review af CO₂e-data. Kun Sustainability har adgang.
[ApiController]
[Route("api/reviews")]
[Authorize(Roles = UserRoles.CanReview)]
public class ReviewsController(ReviewService reviews) : ControllerBase
{
    // Alt, der venter på review.
    [HttpGet]
    public Task<List<ReviewItem>> GetSubmitted() => reviews.GetSubmittedAsync();

    // Godkender eller afviser én værdi. Den indloggede bruger gemmes som reviewer.
    [HttpPost("{co2eDataId:guid}")]
    public async Task<IActionResult> Review(Guid co2eDataId, ReviewDecision decision)
    {
        var errors = await reviews.ReviewAsync(co2eDataId, decision, User.GetUserId());
        return errors.Count > 0 ? BadRequest(errors) : NoContent();
    }
}
