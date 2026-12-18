using System.Globalization;
using System.Net.Http.Json;
using HabitManager.Shared;
 
namespace HabitManager.Maui.Services;
 
// Glabā pieteikušos lietotāju un tā tokenu (arī telefona drošajā glabātuvē, lai nebūtu jāpiesakās katru reizi)
public class AuthService
{
    private const string TokenKey = "auth_token";
    private const string UserKey = "auth_user";
    private const string ExpiryKey = "auth_expires";
 
    // atsevišķs klients pieteikšanai (šim vēl nav tokena)
    private readonly HttpClient _http = new()
    {
        BaseAddress = new Uri(ApiConfig.BaseUrl),
        Timeout = TimeSpan.FromSeconds(5)
    };
 
    public string? Token { get; private set; }
    public string UserId { get; private set; } = "";
 
    // Mēģina atjaunot iepriekšējo sesiju no glabātuves (strādā arī bez servera)
    public async Task<bool> TryRestoreAsync()
    {
        try
        {
            var token = await SecureStorage.Default.GetAsync(TokenKey);
            var user = await SecureStorage.Default.GetAsync(UserKey);
            var expiry = await SecureStorage.Default.GetAsync(ExpiryKey);
 
            if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(user) || string.IsNullOrEmpty(expiry))
                return false;
 
            var expiresAt = DateTime.Parse(expiry, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            if (expiresAt <= DateTime.UtcNow)
                return false;
 
            Token = token;
            UserId = user;
            return true;
        }
        catch
        {
            return false;
        }
    }
 
    public async Task LoginAsync(string username, string password)
    {
        HttpResponseMessage response;
        try
        {
            response = await _http.PostAsJsonAsync("api/auth/login",
                new LoginRequest { Username = username, Password = password });
        }
        catch (Exception)
        {
            throw new ApiException("Nevar sazināties ar serveri. Pieteikšanās nav iespējama bez savienojuma.");
        }
 
        using (response)
        {
            if (!response.IsSuccessStatusCode)
                throw new ApiException(await ReadErrorAsync(response));
 
            var result = await response.Content.ReadFromJsonAsync<LoginResponse>()
                         ?? throw new ApiException("Serveris atgrieza tukšu atbildi.");
 
            Token = result.Token;
            UserId = result.UserId;
 
            try
            {
                await SecureStorage.Default.SetAsync(TokenKey, result.Token);
                await SecureStorage.Default.SetAsync(UserKey, result.UserId);
                await SecureStorage.Default.SetAsync(ExpiryKey,
                    result.ExpiresAt.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture));
            }
            catch
            {
                // ja glabātuve nav pieejama, sesija darbojas līdz lietotnes aizvēršanai
            }
        }
    }
 
    public void Logout()
    {
        Token = null;
        UserId = "";
        SecureStorage.Default.Remove(TokenKey);
        SecureStorage.Default.Remove(UserKey);
        SecureStorage.Default.Remove(ExpiryKey);
    }
 
    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemInfo>();
            if (!string.IsNullOrWhiteSpace(problem?.Detail))
                return problem.Detail;
        }
        catch (Exception)
        {
            // atbilde nav JSON
        }
 
        return $"Servera kļūda ({(int)response.StatusCode}).";
    }
 
    private record ProblemInfo(string? Detail);
}
 