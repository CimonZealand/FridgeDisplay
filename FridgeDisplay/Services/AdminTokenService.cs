using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FridgeDisplay.Models;
using Microsoft.IdentityModel.Tokens;

namespace FridgeDisplay.Services;

public sealed class AdminTokenService(SymmetricSecurityKey signingKey)
{
    public const string Scheme = "AdminBearer";
    public const string Issuer = "FridgeDisplay";
    public const string Audience = "FridgeDisplay.Admin";
    public const string Role = "Admin";

    public string CreateToken(Admin admin)
    {
        var now = DateTime.UtcNow;
        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, admin.Id.ToString()),
                new Claim("role", Role)
            ],
            notBefore: now,
            expires: now.AddMinutes(30),
            signingCredentials: new SigningCredentials(
                signingKey, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
} 