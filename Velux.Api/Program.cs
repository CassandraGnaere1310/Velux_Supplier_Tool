using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Velux.Api.Data;
using Velux.Api.Services;
using Velux.Shared.Model;

// Startpunktet for API'et. Her registreres alle dele, og app'en startes.
var builder = WebApplication.CreateBuilder(args);

// Controllers. IgnoreCycles gør, at objekter der peger på hinanden kan sendes som JSON.
builder.Services
    .AddControllers(o => o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
    .AddJsonOptions(o => o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles);

// Databasen: SQLite i prototypen, via Entity Framework Core.
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=velux5.db"));

// Login med bearer token, som er gyldig i 8 timer.
builder.Services.AddAuthentication(BearerTokenDefaults.AuthenticationScheme)
    .AddBearerToken(o => o.BearerTokenExpiration = TimeSpan.FromHours(8));
builder.Services.AddAuthorization();
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

// Services med forretningsreglerne.
builder.Services.AddSingleton<ComparisonCalculator>();
builder.Services.AddScoped<SupplierService>();
builder.Services.AddScoped<DocumentService>();
builder.Services.AddScoped<ComparisonService>();
builder.Services.AddScoped<ReviewService>();
builder.Services.AddScoped<AdministrationService>();
builder.Services.AddScoped<AccountService>();

// Tillader at klienten (en anden adresse) kalder API'et.
var clientOrigins = builder.Configuration.GetSection("ClientOrigins").Get<string[]>()
                    ?? ["https://localhost:7002", "http://localhost:5002"];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(clientOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// Opretter databasen og fylder testdata i, første gang API'et starter.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    SeedData.Seed(db, app.Environment.ContentRootPath);
}

app.UseHttpsRedirection();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
