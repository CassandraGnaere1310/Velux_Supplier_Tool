using System.Net.Http.Headers;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.JSInterop;
using Velux.Shared.Model;

namespace Velux.Client.Model;

// Holder styr på, hvem der er logget ind. Tokenen gemmes i browseren, så man forbliver logget ind ved genindlæsning.
public partial class UserSession(HttpClient http, IJSRuntime js) : ObservableObject, IUserSession
{
    // Nøglen, tokenen gemmes under i browserens localStorage.
    private const string TokenKey = "velux.accessToken";

    [ObservableProperty] private User? currentUser;
    [ObservableProperty] private bool isRestoring = true;

    public bool IsLoggedIn => CurrentUser is not null;
    public bool IsSupplierRepresentative => Role == UserRoles.SupplierRepresentative;
    public string Role => CurrentUser?.Role ?? "";

    // Har brugeren en af rollerne? Bruges til at skjule menupunkter (selve tjekket sker i API'et).
    public bool IsIn(string roles) => UserRoles.IsIn(CurrentUser?.Role, roles);

    // Logger ind. Returnerer en fejlbesked, eller null hvis det lykkedes.
    public async Task<string?> LoginAsync(string email, string password)
    {
        try
        {
            var token = await http.SendOrThrowAsync<LoginResponse>(HttpMethod.Post, "api/account/login",
                new LoginRequest { Email = email.Trim(), Password = password });
            await UseTokenAsync(token.AccessToken);
            await js.InvokeVoidAsync("localStorage.setItem", TokenKey, token.AccessToken);
            return null;
        }
        catch (ApiException ex)
        {
            await LogoutAsync();
            return string.Join(" ", ex.Errors);
        }
        catch (HttpRequestException)
        {
            return "Could not reach the API. Is Velux.Api running?";
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    // Ved start: bruger den gemte token, hvis der er en.
    public async Task TryRestoreAsync()
    {
        try
        {
            var token = await js.InvokeAsync<string?>("localStorage.getItem", TokenKey);
            if (!string.IsNullOrEmpty(token)) await UseTokenAsync(token);
        }
        catch
        {
            await LogoutAsync();
        }
        finally
        {
            IsRestoring = false;
        }
    }

    // Logger ud og glemmer tokenen.
    public async Task LogoutAsync()
    {
        http.DefaultRequestHeaders.Authorization = null;
        await js.InvokeVoidAsync("localStorage.removeItem", TokenKey);
        CurrentUser = null;
        Changed();
    }

    // Sender tokenen med i alle kald og henter den indloggede bruger.
    private async Task UseTokenAsync(string token)
    {
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        CurrentUser = await http.GetOrThrowAsync<User>("api/account/me");
        Changed();
    }

    // Fortæller siderne, at login-status er ændret.
    private void Changed()
    {
        OnPropertyChanged(nameof(IsLoggedIn));
        OnPropertyChanged(nameof(Role));
    }
}
