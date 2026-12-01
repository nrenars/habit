using HabitManager.Client;
using HabitManager.Web.Components;
using HabitManager.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddScoped<NotificationService>();

var apiBaseUrl = builder.Configuration["Api:BaseUrl"]
    ?? throw new InvalidOperationException("Konfigurācijā trūkst Api:BaseUrl (skat. appsettings.json).");
var userId = builder.Configuration["Api:UserId"] ?? "demo-user-1";

builder.Services.AddHttpClient<IHabitApiClient, HabitApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(5);
    client.DefaultRequestHeaders.Add("X-User-Id", userId);
});

var app = builder.Build();

app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
