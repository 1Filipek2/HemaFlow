namespace HemaFlow.Application;

public interface ICurrentUser
{
    int? BloodEstablishmentId { get; }
    int? HospitalId { get; }
}