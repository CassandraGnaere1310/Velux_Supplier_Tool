using System.Text.Json.Serialization;

namespace Velux.Shared.Model;

// En bruger med én rolle.
public class User
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = UserRoles.Procurement;

    // En deaktiveret bruger kan ikke logge ind.
    public bool IsActive { get; set; } = true;

    // Kun et hash af passwordet gemmes, og det sendes aldrig til klienten.
    [JsonIgnore] public string PasswordHash { get; set; } = "";

    // Kun for en Supplier Representative: den leverandør, brugeren hører til.
    public Guid? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
}

// Rollerne og hvem der må hvad. Bruges både i API'et ([Authorize]) og i menuen på klienten.
public static class UserRoles
{
    public const string Procurement = "ProcurementEmployee";
    public const string Sustainability = "SustainabilityEmployee";
    public const string SupplierRepresentative = "SupplierRepresentative";
    public const string Administrator = "SystemAdministrator";

    public static readonly string[] All = [Procurement, Sustainability, SupplierRepresentative, Administrator];

    // Grupper af roller, skrevet som kommasepareret tekst, fordi [Authorize(Roles = ...)] kræver det.
    public const string VeluxStaff = Procurement + "," + Sustainability + "," + Administrator;
    // Den, der godkender CO₂e-data (Sustainability), må ikke selv indtaste dem (UC1 og UC9).
    public const string CanEnterData = Procurement + "," + SupplierRepresentative;
    public const string CanRegisterSuppliers = Procurement;
    public const string CanSaveComparisons = Procurement;
    public const string CanMaintainRequirements = Procurement;
    public const string CanCompare = Procurement + "," + Sustainability;
    public const string CanReview = Sustainability;

    // Rollens navn, som det vises på skærmen.
    public static string DisplayName(string role) => role switch
    {
        Procurement => "Procurement Employee",
        Sustainability => "Sustainability Employee",
        SupplierRepresentative => "Supplier Representative",
        Administrator => "System Administrator",
        _ => role
    };

    // Er rollen en af rollerne i gruppen?
    public static bool IsIn(string? role, string roles) => role is not null && roles.Split(',').Contains(role);
}
