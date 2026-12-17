using CommunityToolkit.Mvvm.ComponentModel;
using Velux.Client.Model;

namespace Velux.Client.ViewModel;

// Login-siden.
public partial class LoginViewModel(IUserSession session) : ViewModelBase
{
    [ObservableProperty] private string email = "";
    [ObservableProperty] private string password = "";

    // Udfylder e-mail og password med en demo-bruger.
    public void UseDemoAccount(string demoEmail)
    {
        Email = demoEmail;
        Password = "Velux123!";
    }

    public async Task LoginAsync()
    {
        IsBusy = true;
        ClearMessages();
        ErrorMessage = await session.LoginAsync(Email, Password);
        IsBusy = false;
    }
}
