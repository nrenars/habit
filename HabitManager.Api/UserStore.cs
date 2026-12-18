using Microsoft.AspNetCore.Identity;
 
namespace HabitManager.Api;
 
// Demo lietotāji. Id sakrīt ar tiem, kam jau ir ieradumi datubāzē (TestData).
// Paroles netiek glabātas kā teksts, tikai kā hash.
public static class UserStore
{
    private static readonly PasswordHasher<string> Hasher = new();
 
    private static readonly Dictionary<string, string> Hashes = new()
    {
        ["demo-user-1"] = Hasher.HashPassword("demo-user-1", "demo123"),
        ["demo-user-2"] = Hasher.HashPassword("demo-user-2", "demo123")
    };
 
    // Atgriež lietotāja id, ja dati pareizi, citādi null
    public static string? Validate(string? username, string? password)
    {
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            return null;
 
        if (!Hashes.TryGetValue(username, out var hash))
            return null;
 
        var result = Hasher.VerifyHashedPassword(username, hash, password);
        return result == PasswordVerificationResult.Failed ? null : username;
    }
}
 