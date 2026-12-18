using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
 
namespace HabitManager.Api;
 
public static class TokenService
{
    // Izveido parakstītu JWT tokenu, kurā ir lietotāja id (claim "uid")
    public static (string Token, DateTime ExpiresAt) Create(string userId, JwtSettings jwt)
    {
        var expiresAt = DateTime.UtcNow.AddDays(7);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key));
 
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Subject = new ClaimsIdentity(new[] { new Claim("uid", userId) }),
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        });
 
        return (token, expiresAt);
    }
}
 