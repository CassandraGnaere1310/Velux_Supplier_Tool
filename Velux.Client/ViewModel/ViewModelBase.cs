using CommunityToolkit.Mvvm.ComponentModel;
using Velux.Client.Model;

namespace Velux.Client.ViewModel;

// Fælles for alle ViewModels: optaget-status og beskeder.
// [ObservableProperty] laver en property, som siden automatisk opdateres af, når den ændres.
public abstract partial class ViewModelBase : ObservableObject
{
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string? errorMessage;
    [ObservableProperty] private string? statusMessage;

    // Fjerner gamle beskeder.
    protected void ClearMessages()
    {
        ErrorMessage = null;
        StatusMessage = null;
    }

    // Kører en handling, viser "optaget" imens, og laver fejl om til en besked på siden.
    protected async Task RunAsync(Func<Task> action)
    {
        IsBusy = true;
        ClearMessages();
        try
        {
            await action();
        }
        catch (ApiException ex)
        {
            ErrorMessage = string.Join(" ", ex.Errors);
        }
        catch (HttpRequestException)
        {
            ErrorMessage = "Could not reach the API. Is Velux.Api running?";
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
