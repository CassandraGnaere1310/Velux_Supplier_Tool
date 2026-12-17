using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Velux.Client;
using Velux.Client.Model;
using Velux.Client.View;
using Velux.Client.ViewModel;

// Startpunktet for klienten, som kører i browseren (Blazor WebAssembly).
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Alle kald går til API'et på denne adresse (kan ændres i wwwroot/appsettings.json).
var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "https://localhost:7001/";
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(apiBaseUrl) });

// Model-laget: taler med API'et. ViewModels kender kun interfacene (Dependency Inversion).
builder.Services.AddScoped<ISupplierModel, SupplierModelManager>();
builder.Services.AddScoped<IAdministrationModel, AdministrationModelManager>();
builder.Services.AddScoped<FileSaver>();
builder.Services.AddScoped<UserSession>();
builder.Services.AddScoped<IUserSession>(sp => sp.GetRequiredService<UserSession>()); // samme session-objekt

// Laver ViewModels til siderne, og skifter mellem siderne.
builder.Services.AddScoped<ViewModelFactory>();
builder.Services.AddScoped<ViewHandler>();

await builder.Build().RunAsync();
