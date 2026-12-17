using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Velux.Api.Services;
using Velux.Shared.Model;

namespace Velux.Api.Controllers;

// Login og oplysninger om den indloggede bruger.
// Controlleren modtager kun requesten; selve kontrollen ligger i AccountService.
[ApiController]
[Route("api/account")]
public class AccountController(AccountService accounts) : ControllerBase
{
    // Logger brugeren ind. AllowAnonymous: kan kaldes, før man er logget ind.
    [HttpPost("login"), AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        // Tjekker at brugeren findes, er aktiv, og at passwordet passer til det gemte hash.
        var user = await accounts.ValidateAsync(request.Email, request.Password);

        // Samme besked uanset om e-mail eller password er forkert, så man ikke kan gætte gyldige e-mails.
        if (user is null) return Unauthorized(new[] { "Wrong email or password." });

        // Sender en token tilbage med brugerens id, navn, rolle og evt. leverandør.
        // Klienten sender den med i alle senere kald.
        return SignIn(AccountService.CreatePrincipal(user), BearerTokenDefaults.AuthenticationScheme);
    }

    // Returnerer den indloggede bruger, så klienten kan vise de rigtige menupunkter.
    // Svarer 401, hvis brugeren er blevet deaktiveret.
    [HttpGet("me"), Authorize]
    public async Task<ActionResult<User>> Me()
    {
        var user = await accounts.GetUserAsync(User.GetUserId());
        return user is null ? Unauthorized() : user;
    }
}
