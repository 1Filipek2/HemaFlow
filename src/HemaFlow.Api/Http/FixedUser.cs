using HemaFlow.Application;

namespace HemaFlow.Api.Http;

public sealed class FixedUser : ICurrentUser
{
    public int? BloodEstablishmentId => 1;
    public int? HospitalId => 1;
}