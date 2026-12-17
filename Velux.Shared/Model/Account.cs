namespace Velux.Shared.Model;

// Små klasser, der kun bruges til at sende data mellem client og API.

// Det, brugeren indtaster ved login.
public class LoginRequest
{
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
}

// Svaret fra login: den token, klienten sender med i alle senere kald.
public class LoginResponse
{
    public string AccessToken { get; set; } = "";
}

// Administratorens formular til at oprette eller rette en bruger.
public class SaveUserRequest
{
    // Tom ved en ny bruger.
    public Guid? Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = UserRoles.Procurement;
    public bool IsActive { get; set; } = true;
    public Guid? SupplierId { get; set; }

    // Tom betyder: behold det nuværende password.
    public string? NewPassword { get; set; }
}

// Sustainabilitys beslutning i review.
public class ReviewDecision
{
    public bool Approve { get; set; }
    public string SourceType { get; set; } = CO2eData.OwnNumber;

    // Skal udfyldes ved afvisning.
    public string Comment { get; set; } = "";
}

// En indsendt CO₂e-værdi, som venter på review, med de oplysninger siden viser.
public class ReviewItem
{
    public CO2eData Data { get; set; } = new();
    public Guid AlternativeId { get; set; }
    public string AlternativeName { get; set; } = "";
    public string SupplierName { get; set; } = "";

    // Den værdi, der er godkendt i dag, så den nye kan sammenlignes med den.
    public decimal? CurrentApprovedValue { get; set; }
}
