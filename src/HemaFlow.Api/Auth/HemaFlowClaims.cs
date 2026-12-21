using HemaFlow.Domain;

namespace HemaFlow.Api.Auth;

public static class HemaFlowClaims
{
    public const string UserId = "sub";
    public const string Email = "email";
    public const string Role = "role";
    public const string BloodEstablishmentId = "blood_establishment_id";
    public const string HospitalId = "hospital_id";
}

public static class Roles
{
    public const string LabTechnician = nameof(UserRole.LabTechnician);
    public const string Hospital = nameof(UserRole.Hospital);
}