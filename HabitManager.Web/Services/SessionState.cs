using HabitManager.Client;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace HabitManager.Web.Services;

// Glabā pieteikušos lietotāju un tokenu (vienai pārlūka cilnei / "circuit").
// Tokens tiek saglabāts arī pārlūka sessionStorage (šifrēts), lai pēc lapas pārlādes nav jāpiesakās vēlreiz.
public class SessionState(ProtectedSessionStorage storage, AuthApiClient auth) : ITokenProvider
{
    private const string StorageKey = "habit-session";

    private record StoredSession(string Token, string UserId, DateTime ExpiresAt);

    public string? Token { get; private set; }
    public string? UserId { get; private set; }
    private DateTime ExpiresAt { get; set; }

    public bool Initialized { get; private set; }
    public bool IsAuthenticated => !string.IsNullOrEmpty(Token) && ExpiresAt > DateTime.UtcNow;

    public event Action? Changed;

    // Nolasa saglabāto sesiju (jāizsauc pēc pirmā renderēšanas, jo vajag JS)
    public async Task InitializeAsync()
    {
        if (Initialized)
            return;

        try
        {
            var result = await storage.GetAsync<StoredSession>(StorageKey);
            if (result.Success && result.Value is { } saved && saved.ExpiresAt.ToUniversalTime() > DateTime.UtcNow)
                Set(saved.Token, saved.UserId, saved.ExpiresAt.ToUniversalTime());
        }
        catch
        {
            // nevar nolasīt (piem., dati šifrēti ar veco atslēgu): paliekam atslēgti
        }

        Initialized = true;
        Changed?.Invoke();
    }

    public async Task LoginAsync(string username, string password)
    {
        var result = await auth.LoginAsync(username, password);
        var expires = result.ExpiresAt.ToUniversalTime();

        Set(result.Token, result.UserId, expires);
        await storage.SetAsync(StorageKey, new StoredSession(result.Token, result.UserId, expires));
        Changed?.Invoke();
    }

    public async Task LogoutAsync()
    {
        Clear();
        await storage.DeleteAsync(StorageKey);
        Changed?.Invoke();
    }

    // Serveris teica 401 (token beidzies vai nederīgs)
    public void HandleUnauthorized()
    {
        Clear();
        _ = storage.DeleteAsync(StorageKey).AsTask();
        Changed?.Invoke();
    }

    private void Set(string token, string userId, DateTime expiresAt)
    {
        Token = token;
        UserId = userId;
        ExpiresAt = expiresAt;
    }

    private void Clear()
    {
        Token = null;
        UserId = null;
        ExpiresAt = DateTime.MinValue;
    }
}