namespace HabitManager.Api;

// Iestatījumi no appsettings.json sadaļas "Jwt"
public class JwtSettings
{
    public string Key { get; set; } = "";        // slepenā atslēga (vismaz 32 simboli)
    public string Issuer { get; set; } = "";     // kas izdod tokenus
    public string Audience { get; set; } = "";   // kam tokeni paredzēti
}