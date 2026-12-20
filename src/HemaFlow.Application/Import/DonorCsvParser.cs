using System.ComponentModel.DataAnnotations;
using System.Globalization;
using HemaFlow.Application.Dto;
using HemaFlow.Domain;

namespace HemaFlow.Application.Import;

public readonly record struct DonorIdentity(string FirstName, string LastName, DateOnly DateOfBirth)
{
    public static DonorIdentity Of(string firstName, string lastName, DateOnly dateOfBirth) =>
        new(firstName.ToLowerInvariant(), lastName.ToLowerInvariant(), dateOfBirth);
}

public sealed record DonorCsvResult(IReadOnlyList<Donor> Donors, ImportSummary Summary);

public sealed class DonorCsvParser(TimeProvider time, DonationSettings settings)
{
    public const string Header = "firstName;lastName;dateOfBirth;bloodGroup;email";

    private const int MaxNameLength = 100;
    private const int MaxEmailLength = 200;

    public async Task<DonorCsvResult> ParseAsync(Stream file, int bloodEstablishmentId,
        IEnumerable<DonorIdentity> existingDonors, CancellationToken ct)
    {
        var known = existingDonors.ToHashSet();
        var today = time.Today();
        var donors = new List<Donor>();
        var errors = new List<ImportError>();

        await foreach (var row in CsvReader.ReadAsync(file, Header, MapDonor, ct))
        {
            if (row.Value is { } donor) donors.Add(donor);
            else errors.Add(new ImportError(row.Line, row.Error!));
        }

        return new DonorCsvResult(donors,
            new ImportSummary(donors.Count + errors.Count, donors.Count, errors.Count, errors));

        Donor MapDonor(string[] columns)
        {
            var donor = ToDonor(columns, bloodEstablishmentId, today);
            if (!known.Add(DonorIdentity.Of(donor.FirstName, donor.LastName, donor.DateOfBirth)))
                throw new InvalidInputException("The donor already exists.");
            return donor;
        }
    }

    private Donor ToDonor(string[] columns, int bloodEstablishmentId, DateOnly today)
    {
        if (columns.Length != 5) throw new FormatException($"Expected 5 columns, the row has {columns.Length}.");

        var values = columns.Select(c => c.Trim()).ToArray();
        if (values[0].Length > MaxNameLength || values[1].Length > MaxNameLength)
            throw new FormatException($"A name can have at most {MaxNameLength} characters.");
        if (!DateOnly.TryParseExact(values[2], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None,
                out var dateOfBirth))
            throw new FormatException($"Invalid date of birth '{values[2]}', expected format yyyy-MM-dd.");
        if (values[4] != "" && (values[4].Length > MaxEmailLength || !new EmailAddressAttribute().IsValid(values[4])))
            throw new FormatException("Invalid email.");

        return Donor.Register(values[0], values[1], dateOfBirth, BloodGroup.Parse(values[3]), bloodEstablishmentId,
            values[4], today, settings);
    }
}