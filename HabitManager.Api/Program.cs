using System.Text;
using System.Text.Json.Serialization;
using HabitManager.Api;
using HabitManager.Application;
using HabitManager.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

// --- JWT autentifikācija ---
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()
    ?? throw new InvalidOperationException("appsettings.json trūkst sadaļas 'Jwt'.");
builder.Services.AddSingleton(jwt);

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key))
        };
    });
builder.Services.AddAuthorization();
// ---------------------------

var configuredConnectionString = builder.Configuration.GetConnectionString("Habits") ?? "Data Source=habits.db";
var connectionString = ConnectionStringResolver.Resolve(configuredConnectionString, builder.Environment.ContentRootPath);

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddScoped<HabitService>();

var app = builder.Build();

await app.InitializeDatabaseAsync();

app.Use(async (context, next) =>
{
    await next();
    Console.WriteLine($"{DateTime.Now:T} {context.Request.Method} {context.Request.Path} -> {context.Response.StatusCode}");
});

app.UseExceptionHandler();

app.UseAuthentication();   // nolasa tokenu no Authorization galvenes
app.UseAuthorization();    // pārbauda, vai endpointam vajag pieteikušos lietotāju

app.MapAuthEndpoints();
app.MapHabitEndpoints();

app.Run();