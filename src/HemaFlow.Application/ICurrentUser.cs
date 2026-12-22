namespace HemaFlow.Application;

public interface ICurrentUser
{
    int? UserId { get; }
    int? BloodEstablishmentId { get; }
    int? HospitalId { get; }
}

public static class CurrentUserExtensions
{
    public static int RequireBloodEstablishmentId(this ICurrentUser user) => user.BloodEstablishmentId
        ?? throw new ForbiddenException("The operation requires a lab technician with a blood establishment.");

    public static int RequireHospitalId(this ICurrentUser user) => user.HospitalId
        ?? throw new ForbiddenException("The operation requires a hospital user.");
}