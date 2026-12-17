using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Velux.Shared.Model;

namespace Velux.Api.Data;

// Fylder databasen med testdata fra datagrundlaget: én CSV-fil pr. tabel i ER-diagrammet.
// Comparison.csv og ComparisonResult.csv er kun forventede resultater; sammenligninger laves i app'en.
public static class SeedData
{
    // Alle demo-brugere får dette password.
    public const string DemoPassword = "Velux123!";

    public static void Seed(AppDbContext db, string contentRoot)
    {
        // Seed kun, hvis databasen er tom.
        if (db.Categories.Any()) return;

        // Id'erne i CSV-filerne er korte tekster (fx SUP-HYDRO). De slås op i ordbøger og bliver til Guids.

        var folder = Path.Combine(contentRoot, "Data", "csv");

        var suppliers = new Dictionary<string, Supplier>();
        foreach (var r in ReadCsv(folder, "Supplier.csv"))
            suppliers[r["Id"]] = new Supplier { Name = r["Name"], Country = r["Country"] };

        // Brugere. Passwordet gemmes kun som hash.
        var users = new Dictionary<string, User>();
        var hasher = new PasswordHasher<User>();
        foreach (var r in ReadCsv(folder, "User.csv"))
        {
            var user = new User
            {
                Name = r["Name"],
                Email = r["Email"],
                Role = Role(r["Role"]),
                IsActive = bool.Parse(r["IsActive"]),
                Supplier = r["SupplierId"] == "" ? null : suppliers[r["SupplierId"]]
            };
            user.PasswordHash = hasher.HashPassword(user, DemoPassword);
            users[r["Id"]] = user;
        }

        // Kategorier, krav, materialer og tekniske værdier.
        var categories = new Dictionary<string, MaterialCategory>();
        foreach (var r in ReadCsv(folder, "MaterialCategory.csv"))
            categories[r["Id"]] = new MaterialCategory
            {
                Name = r["Name"], FunctionalUnit = r["FunctionalUnit"], KgPerFunctionalUnit = Number(r["KgPerFunctionalUnit"])
            };

        foreach (var r in ReadCsv(folder, "TechnicalRequirement.csv"))
        {
            var category = categories[r["MaterialCategoryId"]];
            category.Requirements.Add(new TechnicalRequirement
            {
                Property = r["Property"],
                RequiredValue = Number(r["RequiredValue"]),
                Unit = r["Unit"],
                MaterialCategoryId = category.Id
            });
        }

        var alternatives = new Dictionary<string, MaterialAlternative>();
        foreach (var r in ReadCsv(folder, "MaterialAlternative.csv"))
            alternatives[r["Id"]] = new MaterialAlternative
            {
                Name = r["Name"],
                Category = categories[r["MaterialCategoryId"]],
                Supplier = suppliers[r["SupplierId"]]
            };

        foreach (var r in ReadCsv(folder, "TechnicalSpecification.csv"))
            alternatives[r["MaterialAlternativeId"]].TechnicalSpecifications.Add(new TechnicalSpecification
            {
                Property = r["Property"],
                Value = Number(r["Value"]),
                Unit = r["Unit"]
            });

        // CO₂e-data og dokumenter.
        var co2eData = new Dictionary<string, CO2eData>();
        foreach (var r in ReadCsv(folder, "CO2eData.csv"))
        {
            var data = new CO2eData
            {
                Value = Number(r["Value"]),
                SourceType = r["SourceType"],
                Status = r["Status"],
                Version = int.Parse(r["Version"]),
                RejectionReason = r["RejectionReason"],
                SubmittedDate = Date(r["SubmittedDate"]) ?? DateTimeOffset.Now,
                ReviewedDate = Date(r["ReviewedDate"]),
                ReviewedByUserId = r["ReviewedByUserId"] == "" ? null : users[r["ReviewedByUserId"]].Id
            };
            alternatives[r["MaterialAlternativeId"]].CO2eData.Add(data);
            co2eData[r["Id"]] = data;
        }

        foreach (var r in ReadCsv(folder, "Document.csv"))
            co2eData[r["CO2eDataId"]].Documents.Add(new Document
            {
                Type = r["Type"],
                FileName = r["FileName"],
                UploadDate = DateOnly.Parse(r["UploadDate"], CultureInfo.InvariantCulture)
            });

        // Valutakurser og priser.
        var exchangeRates = new Dictionary<string, ExchangeRate>();
        foreach (var r in ReadCsv(folder, "ExchangeRate.csv"))
            exchangeRates[r["Id"]] = new ExchangeRate { Currency = r["Currency"], RateToDKK = Number(r["RateToDKK"]) };

        foreach (var r in ReadCsv(folder, "Price.csv"))
            alternatives[r["MaterialAlternativeId"]].Prices.Add(new Price
            {
                Amount = Number(r["Amount"]),
                Currency = r["Currency"],
                Version = int.Parse(r["Version"]),
                ValidFrom = DateOnly.Parse(r["ValidFrom"], CultureInfo.InvariantCulture),
                ExchangeRateId = r["ExchangeRateId"] == "" ? null : exchangeRates[r["ExchangeRateId"]].Id
            });

        // Gem det hele. Underliggende data (priser, CO₂e osv.) gemmes med deres materiale.
        db.AddRange(exchangeRates.Values);
        db.AddRange(suppliers.Values);
        db.AddRange(users.Values);
        db.AddRange(categories.Values);
        db.AddRange(alternatives.Values);
        db.SaveChanges();
    }

    // Oversætter rollen i User.csv til rollen i koden.
    private static string Role(string role) => role switch
    {
        "Procurement" => UserRoles.Procurement,
        "Sustainability" => UserRoles.Sustainability,
        "SupplierRepresentative" => UserRoles.SupplierRepresentative,
        "SystemAdministrator" => UserRoles.Administrator,
        _ => throw new InvalidDataException($"Unknown role in User.csv: {role}")
    };

    // Tal i CSV-filerne bruger punktum som decimaltegn.
    private static decimal Number(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);

    private static DateTimeOffset? Date(string value) =>
        value == "" ? null : new DateTimeOffset(DateTime.Parse(value, CultureInfo.InvariantCulture));

    // Læser en CSV-fil. Hver række bliver en ordbog fra kolonnenavn til værdi.
    private static List<Dictionary<string, string>> ReadCsv(string folder, string fileName)
    {
        var lines = File.ReadAllLines(Path.Combine(folder, fileName)).Where(l => l.Trim() != "").ToList();
        var header = SplitLine(lines[0]);
        return lines.Skip(1)
            .Select(SplitLine)
            .Select(values => header.Select((h, i) => (h, v: i < values.Count ? values[i] : ""))
                .ToDictionary(x => x.h, x => x.v))
            .ToList();
    }

    // Deler en linje ved komma, men ikke komma inde i anførselstegn.
    private static List<string> SplitLine(string line)
    {
        var values = new List<string>();
        var current = "";
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"' && quoted && i + 1 < line.Length && line[i + 1] == '"') { current += '"'; i++; }
            else if (c == '"') quoted = !quoted;
            else if (c == ',' && !quoted) { values.Add(current.Trim()); current = ""; }
            else current += c;
        }
        values.Add(current.Trim());
        return values;
    }
}
