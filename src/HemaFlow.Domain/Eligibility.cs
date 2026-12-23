using System.Linq.Expressions;

namespace HemaFlow.Domain;

public enum Eligibility { Eligible, IntervalDeferral, AgeDeferral }

public static class EligibilityRule
{
    private static readonly Expression<Func<DateOnly, IEnumerable<DateOnly>, DateOnly, DonationSettings, Eligibility>>
        Definition = (dateOfBirth, donationDates, date, s) =>
            dateOfBirth > date || dateOfBirth.AddYears(s.MinAge) > date || dateOfBirth.AddYears(s.MaxAge + 1) <= date
                ? Eligibility.AgeDeferral
                : donationDates.Any(d => d > date.AddDays(-s.MinIntervalDays) && d < date.AddDays(s.MinIntervalDays))
                    ? Eligibility.IntervalDeferral
                    : Eligibility.Eligible;

    private static readonly Expression<Func<IEnumerable<DateOnly>, DateOnly, DonationSettings, DateOnly?>>
        NextEligibleDateDefinition = (donationDates, date, s) =>
            donationDates.Any(d => d > date.AddDays(-s.MinIntervalDays))
                ? donationDates.Max(d => (DateOnly?)d)!.Value.AddDays(s.MinIntervalDays)
                : null;

    private static readonly Func<DateOnly, IEnumerable<DateOnly>, DateOnly, DonationSettings, Eligibility> Evaluated =
        Definition.Compile();

    public static Eligibility Evaluate(DateOnly dateOfBirth, IEnumerable<DateOnly> donationDates, DateOnly date,
        DonationSettings settings) =>
        Evaluated(dateOfBirth, donationDates, date, settings);

    public static Expression<Func<Donor, Eligibility>> AsExpression(DateOnly date, DonationSettings settings)
    {
        var d = Expression.Parameter(typeof(Donor), "d");
        var body = LambdaInliner.Inline(Definition, DonorDateOfBirth(d), DonationDates(d), Expression.Constant(date),
            Expression.Constant(settings));
        return Expression.Lambda<Func<Donor, Eligibility>>(body, d);
    }

    public static Expression<Func<Donor, DateOnly?>> NextEligibleDateExpression(DateOnly date,
        DonationSettings settings)
    {
        var d = Expression.Parameter(typeof(Donor), "d");
        var body = LambdaInliner.Inline(NextEligibleDateDefinition, DonationDates(d), Expression.Constant(date),
            Expression.Constant(settings));
        return Expression.Lambda<Func<Donor, DateOnly?>>(body, d);
    }

    public static Expression<Func<Donor, bool>> Filter(bool eligible, DateOnly date, DonationSettings settings)
    {
        var expression = AsExpression(date, settings);
        var eligibleValue = Expression.Constant(Eligibility.Eligible);
        Expression comparison = eligible
            ? Expression.Equal(expression.Body, eligibleValue)
            : Expression.NotEqual(expression.Body, eligibleValue);
        return Expression.Lambda<Func<Donor, bool>>(comparison, expression.Parameters);
    }

    private static Expression DonorDateOfBirth(ParameterExpression d) =>
        Expression.Property(d, nameof(Donor.DateOfBirth));

    private static Expression DonationDates(ParameterExpression d)
    {
        Expression<Func<Donor, IEnumerable<DateOnly>>> dates = x => x.Donations.Select(o => o.Date);
        return LambdaInliner.Inline(dates, d);
    }
}