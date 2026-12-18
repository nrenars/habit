using HabitManager.Maui.Services;

namespace HabitManager.Maui.Views;

public partial class LoginPage : ContentPage
{
    private readonly AuthService _auth;
    private readonly IHabitApiClient _api;

    public LoginPage(AuthService auth, IHabitApiClient api)
    {
        InitializeComponent();
        _auth = auth;
        _api = api;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // ja telefonā jau ir derīga sesija, pieteikšanās nav jāatkārto (strādā arī bez servera)
        if (await _auth.TryRestoreAsync())
            await EnterAppAsync();
    }

    private async void OnLoginClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;
        LoginButton.IsEnabled = false;

        try
        {
            await _auth.LoginAsync(UsernameEntry.Text ?? "", PasswordEntry.Text ?? "");
            await EnterAppAsync();
        }
        catch (ApiException ex)
        {
            ErrorLabel.Text = ex.Message;
            ErrorLabel.IsVisible = true;
        }
        finally
        {
            LoginButton.IsEnabled = true;
        }
    }

    private async Task EnterAppAsync()
    {
        // lai cits lietotājs neredzētu iepriekšējā lietotāja lokālos datus
        if (_api is OfflineHabitApiClient offline)
            await offline.UseUserAsync(_auth.UserId);

        if (Application.Current?.Windows.FirstOrDefault() is { } window)
            window.Page = new AppShell();
    }
}