using System.Linq.Expressions;
using HemaFlow.Domain;

namespace HemaFlow.Application.Dto;

public sealed record BloodEstablishmentResponse(int Id, string Name, string City, string Code);

public sealed record HospitalResponse(int Id, string Name, string City, string Code, int BloodEstablishmentId);

public sealed record DonorResponse(int Id, string FirstName, string LastName, DateOnly DateOfBirth, string BloodGroup,
    string? Email, int BloodEstablishmentId, int DonationCount, DateOnly? LastDonationDate, Eligibility Eligibility,
    DateOnly? NextEligibleDate)
{
    private static readonly Expression<Func<Donor, Eligibility, DateOnly?, DonorResponse>> Template =
        (d, eligibility, nextEligibleDate) =>
            new DonorResponse(
                d.Id, d.FirstName, d.LastName, d.DateOfBirth,
                BloodGroupNotation.Format(d.BloodGroup.Abo, d.BloodGroup.IsRhDPositive),
                d.Email, d.BloodEstablishmentId,
                d.Donations.Count,
                d.Donations.Max(o => (DateOnly?)o.Date),
                eligibility, nextEligibleDate);

    public static Expression<Func<Donor, DonorResponse>> Projection(DateOnly today, DonationSettings settings)
    {
        var d = Template.Parameters[0];
        var body = LambdaInliner.Inline(Template, d,
            LambdaInliner.Inline(EligibilityRule.AsExpression(today, settings), d),
            LambdaInliner.Inline(EligibilityRule.NextEligibleDateExpression(today, settings), d));
        return Expression.Lambda<Func<Donor, DonorResponse>>(body, d);
    }
}