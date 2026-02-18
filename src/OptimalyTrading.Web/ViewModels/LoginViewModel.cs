using DotVVM.Framework.ViewModel;

namespace OptimalyTrading.Web.ViewModels;

public class LoginViewModel : DotvvmViewModelBase
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }

    public async Task Login()
    {
        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Zadejte uživatelské jméno a heslo.";
            return;
        }

        Context.RedirectToRoute("Default");
    }
}
