using HemaFlow.Application.Dto;
using HemaFlow.Application.Services;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace HemaFlow.Api.Auth;

public sealed class JwtTokenIssuer(JwtSettings settings, TimeProvider time)
{
    private readonly JsonWebTokenHandler _handler = new();
    private readonly SigningCredentials _credentials = new(settings.SigningKey(), SecurityAlgorithms.HmacSha256);

    public LoginResponse Issue(AuthenticatedUser user)
    {
        var now = time.GetUtcNow();
        var expiresAt = now.AddMinutes(settings.LifetimeMinutes);
        var claims = new Dictionary<string, object>
        {
            [HemaFlowClaims.UserId] = user.Id.ToString(),
            [HemaFlowClaims.Email] = user.Email,
            [HemaFlowClaims.Role] = user.Role.ToString(),
        };
        if (user.BloodEstablishmentId is { } establishmentId)
            claims[HemaFlowClaims.BloodEstablishmentId] = establishmentId.ToString();
        if (user.HospitalId is { } hospitalId)
            claims[HemaFlowClaims.HospitalId] = hospitalId.ToString();

        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            Claims = claims,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = _credentials,
        });
        return new LoginResponse(token, expiresAt, user.Role, user.BloodEstablishmentId, user.HospitalId);
    }
}