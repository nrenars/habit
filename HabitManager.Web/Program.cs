using HabitManager.Client;
using HabitManager.Web.Components;
using HabitManager.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddScoped<NotificationService>();

// pieteikušais lietotājs + tokens (viena instance katrai pārlūka cilnei)
builder.Services.AddScoped<SessionState>();
builder.Services.AddScoped<ITokenProvider>(sp => sp.GetRequiredService<SessionState>());

var apiBaseUrl = builder.Configuration["Api:BaseUrl"]
    ?? throw new InvalidOperationException("Api:BaseUrl is missing from the configuration (see appsettings.json).");

void ConfigureClient(HttpClient client)
{
    client.BaseAddress = new Uri(apiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(5);
}

builder.Services.AddHttpClient<IHabitApiClient, HabitApiClient>(ConfigureClient);
builder.Services.AddHttpClient<AuthApiClient>(ConfigureClient);

var app = builder.Build();

app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();