using HemaFlow.Application;

namespace HemaFlow.Api.Http;

public sealed class FixedLabTechnician : ICurrentUser
{
    public int? BloodEstablishmentId => 1;
}