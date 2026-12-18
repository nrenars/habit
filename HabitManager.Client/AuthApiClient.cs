using System.Net.Http.Json;
using HabitManager.Shared;

namespace HabitManager.Client;

// Pieteikšanās: POST api/auth/login (šim vēl nav tokena)
public class AuthApiClient(HttpClient http)
{
    public async Task<LoginResponse> LoginAsync(string username, string password)
    {
        HttpResponseMessage response;
        try
        {
            response = await http.PostAsJsonAsync("api/auth/login",
                new LoginRequest { Username = username, Password = password });
        }
        catch (Exception)
        {
            throw new ApiException("Cannot reach the server. Check that the API is running.");
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
                throw new ApiException(await HabitApiClient.ReadErrorAsync(response));

            return await response.Content.ReadFromJsonAsync<LoginResponse>()
                   ?? throw new ApiException("The server returned an empty response.");
        }
    }
}