using Microsoft.EntityFrameworkCore;
using Velux.Shared.Model;

namespace Velux.Api.Data;

// Forbindelsen til databasen. Tabellerne svarer til ER-diagrammet.
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<MaterialCategory> Categories => Set<MaterialCategory>();
    public DbSet<TechnicalRequirement> TechnicalRequirements => Set<TechnicalRequirement>();
    public DbSet<MaterialAlternative> Alternatives => Set<MaterialAlternative>();
    public DbSet<TechnicalSpecification> TechnicalSpecifications => Set<TechnicalSpecification>();
    public DbSet<Price> Prices => Set<Price>();
    public DbSet<ExchangeRate> ExchangeRates => Set<ExchangeRate>();
    public DbSet<CO2eData> CO2eData => Set<CO2eData>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<Comparison> Comparisons => Set<Comparison>();
    public DbSet<ComparisonResult> ComparisonResults => Set<ComparisonResult>();

    // Her beskrives nøgler og relationer mellem tabellerne.
    protected override void OnModelCreating(ModelBuilder b)
    {
        // Id'erne laves i koden (Guid), ikke af databasen.
        foreach (var type in b.Model.GetEntityTypes())
        {
            var id = type.FindProperty("Id");
            if (id is not null) id.ValueGenerated = Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.Never;
        }

        // Unikke værdier: én bruger pr. e-mail, én leverandør pr. navn, én kurs pr. valuta.
        b.Entity<User>().HasIndex(u => u.Email).IsUnique();
        b.Entity<User>().HasOne(u => u.Supplier).WithMany().HasForeignKey(u => u.SupplierId);
        b.Entity<Supplier>().HasIndex(s => s.Name).IsUnique();
        b.Entity<ExchangeRate>().HasIndex(r => r.Currency).IsUnique();

        // Kategori, materiale, leverandør og tekniske data.
        b.Entity<MaterialCategory>().HasMany(c => c.Requirements).WithOne().HasForeignKey(r => r.MaterialCategoryId);
        b.Entity<MaterialAlternative>().HasOne(a => a.Category).WithMany(c => c.Alternatives).HasForeignKey(a => a.MaterialCategoryId);
        b.Entity<MaterialAlternative>().HasOne(a => a.Supplier).WithMany(s => s.Alternatives).HasForeignKey(a => a.SupplierId);
        b.Entity<MaterialAlternative>().HasMany(a => a.TechnicalSpecifications).WithOne().HasForeignKey(s => s.MaterialAlternativeId);

        // Priser. En pris peger på sin valutakurs.
        b.Entity<MaterialAlternative>().HasMany(a => a.Prices).WithOne().HasForeignKey(p => p.MaterialAlternativeId);
        b.Entity<Price>().HasOne<ExchangeRate>().WithMany().HasForeignKey(p => p.ExchangeRateId).OnDelete(DeleteBehavior.Restrict);

        // CO₂e-data. Hver version peger på den, der reviewede den, og har 0..* dokumenter.
        b.Entity<MaterialAlternative>().HasMany(a => a.CO2eData).WithOne().HasForeignKey(d => d.MaterialAlternativeId);
        b.Entity<CO2eData>().HasOne<User>().WithMany().HasForeignKey(d => d.ReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<CO2eData>().HasMany(d => d.Documents).WithOne().HasForeignKey(d => d.CO2eDataId).OnDelete(DeleteBehavior.Cascade);

        // En gemt sammenligning gemmes sammen med sine resultater. Slettes den, slettes resultaterne også.
        b.Entity<Comparison>().HasOne<User>().WithMany().HasForeignKey(c => c.UserId);
        b.Entity<Comparison>().HasMany(c => c.Results).WithOne().HasForeignKey(r => r.ComparisonId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ComparisonResult>().HasOne(r => r.MaterialAlternative).WithMany().HasForeignKey(r => r.MaterialAlternativeId)
            .OnDelete(DeleteBehavior.Restrict);

        // Den tekniske status gemmes som tekst (Met, NotMet, Unknown).
        b.Entity<ComparisonResult>().Property(r => r.TechnicalStatus).HasConversion<string>();
    }
}
