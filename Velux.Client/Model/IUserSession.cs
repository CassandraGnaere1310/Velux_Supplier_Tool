namespace Velux.Client.Model;

// Det LoginViewModel skal bruge fra sessionen (NFR6: ViewModels kender kun interfaces).
public interface IUserSession
{
    Task<string?> LoginAsync(string email, string password);
}
