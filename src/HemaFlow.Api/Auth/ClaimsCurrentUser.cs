using HemaFlow.Application;

namespace HemaFlow.Api.Auth;

public sealed class ClaimsCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public int? UserId => ReadId(HemaFlowClaims.UserId);
    public int? BloodEstablishmentId => ReadId(HemaFlowClaims.BloodEstablishmentId);
    public int? HospitalId => ReadId(HemaFlowClaims.HospitalId);

    private int? ReadId(string claimType) =>
        int.TryParse(accessor.HttpContext?.User.FindFirst(claimType)?.Value, out var id) ? id : null;
}