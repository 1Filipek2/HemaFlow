using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace HemaFlow.Api.Auth;

public sealed class JwtSettings
{
    public string Issuer { get; init; } = "HemaFlow";
    public string Audience { get; init; } = "HemaFlow";
    public string Key { get; init; } = "";
    public int LifetimeMinutes { get; init; } = 480;

    public SymmetricSecurityKey SigningKey()
    {
        var bytes = Encoding.UTF8.GetBytes(Key);
        if (bytes.Length < 32) throw new InvalidOperationException("HemaFlow:Jwt:Key must have at least 32 bytes.");
        return new SymmetricSecurityKey(bytes);
    }

    public TokenValidationParameters ValidationParameters() => new()
    {
        ValidIssuer = Issuer,
        ValidAudience = Audience,
        IssuerSigningKey = SigningKey(),
        NameClaimType = HemaFlowClaims.Email,
        RoleClaimType = HemaFlowClaims.Role,
        ClockSkew = TimeSpan.FromSeconds(30),
    };
}