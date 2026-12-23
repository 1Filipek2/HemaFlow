using System.Linq.Expressions;
using HemaFlow.Domain;

namespace HemaFlow.Application.Dto;

public sealed record BloodEstablishmentResponse(int Id, string Name, string City, string Code);

public sealed record HospitalResponse(int Id, string Name, string City, string Code, int BloodEstablishmentId);

public sealed record BloodUnitResponse(int Id, int DonationId, int BloodEstablishmentId, ComponentType ComponentType,
    string BloodGroup, int VolumeMl, DateOnly ExpiryDate, bool IsExpired, BloodUnitStatus Status, int? BloodRequestId,
    string? DiscardReason)
{
    public static Expression<Func<BloodUnit, BloodUnitResponse>> Projection(DateOnly today) =>
        u => new BloodUnitResponse(
            u.Id, u.DonationId, u.BloodEstablishmentId, u.ComponentType,
            BloodGroupNotation.Format(u.BloodGroup.Abo, u.BloodGroup.IsRhDPositive),
            u.VolumeMl, u.ExpiryDate, u.ExpiryDate < today, u.Status, u.BloodRequestId, u.DiscardReason);
}

public sealed record DonationResponse(int Id, int DonorId, int BloodEstablishmentId, DateOnly Date, int VolumeMl,
    DonationStatus Status, DateTimeOffset? TestedAt, string? TestNote, IReadOnlyList<BloodUnitResponse> Units,
    uint Version) : IVersionedResponse;

public sealed record BloodRequestResponse(int Id, int HospitalId, string HospitalName, int BloodEstablishmentId,
    ComponentType ComponentType, string? PatientBloodGroup, int Quantity, Priority Priority, string? Note,
    BloodRequestStatus Status, HoldReason? HoldReason, DateTimeOffset CreatedAt, DateTimeOffset? IssuedAt,
    IReadOnlyList<int> AllocatedUnitIds, uint Version) : IVersionedResponse
{
    public static readonly Expression<Func<BloodRequest, BloodRequestResponse>> Projection =
        r => new BloodRequestResponse(
            r.Id, r.HospitalId, r.Hospital.Name, r.BloodEstablishmentId, r.ComponentType,
            r.PatientAboGroup.HasValue
                ? BloodGroupNotation.Format(r.PatientAboGroup.Value, r.PatientIsRhDPositive!.Value)
                : null,
            r.Quantity, r.Priority, r.Note, r.Status, r.HoldReason, r.CreatedAt, r.IssuedAt,
            r.Units.OrderBy(u => u.Id).Select(u => u.Id).ToList(), r.Version);
}

public sealed record ChangeEntryResponse(int Id, ChangeAction Action, DateTimeOffset ChangedAt, int ChangedByUserId,
    string ChangedByEmail, IReadOnlyList<FieldChange> Changes)
{
    public static readonly Expression<Func<ChangeEntry, ChangeEntryResponse>> Projection =
        c => new ChangeEntryResponse(c.Id, c.Action, c.ChangedAt, c.ChangedByUserId, c.ChangedByUser.Email,
            c.Changes.ToList());
}

public sealed record MonthlyUsage(int HospitalId, string HospitalName, int Year, int Month, int UnitCount,
    int VolumeMl);

public sealed record StockAvailability(ComponentType ComponentType, string BloodGroup, StockLevel Level);

public sealed record ImportError(int Line, string Reason);

public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt, UserRole Role,
    int? BloodEstablishmentId, int? HospitalId);

public sealed record ImportSummary(int Processed, int Imported, int Rejected, IReadOnlyList<ImportError> Errors);

public sealed record DonorResponse(int Id, string FirstName, string LastName, DateOnly DateOfBirth, string BloodGroup,
    string? Email, int BloodEstablishmentId, int DonationCount, DateOnly? LastDonationDate, Eligibility Eligibility,
    DateOnly? NextEligibleDate, uint Version) : IVersionedResponse
{
    private static readonly Expression<Func<Donor, Eligibility, DateOnly?, DonorResponse>> Template =
        (d, eligibility, nextEligibleDate) =>
            new DonorResponse(
                d.Id, d.FirstName, d.LastName, d.DateOfBirth,
                BloodGroupNotation.Format(d.BloodGroup.Abo, d.BloodGroup.IsRhDPositive),
                d.Email, d.BloodEstablishmentId,
                d.Donations.Count,
                d.Donations.Max(o => (DateOnly?)o.Date),
                eligibility, nextEligibleDate, d.Version);

    public static Expression<Func<Donor, DonorResponse>> Projection(DateOnly today, DonationSettings settings)
    {
        var d = Template.Parameters[0];
        var body = LambdaInliner.Inline(Template, d,
            LambdaInliner.Inline(EligibilityRule.AsExpression(today, settings), d),
            LambdaInliner.Inline(EligibilityRule.NextEligibleDateExpression(today, settings), d));
        return Expression.Lambda<Func<Donor, DonorResponse>>(body, d);
    }
}