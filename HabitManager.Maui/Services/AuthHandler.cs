using System.Net.Http.Headers;

namespace HabitManager.Maui.Services;

// Pievieno tokenu katram pieprasījumam uz Api: Authorization: Bearer <token>
public class AuthHandler(AuthService auth) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(auth.Token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

        return base.SendAsync(request, cancellationToken);
    }
}