using HemaFlow.Application.Dto;
using HemaFlow.Application.Import;
using HemaFlow.Domain;
using Microsoft.EntityFrameworkCore;

namespace HemaFlow.Application.Services;

public sealed class DonorImportService(IHemaFlowDbContext db, ICurrentUser currentUser, DonorCsvParser parser)
{
    public async Task<ImportSummary> ImportAsync(Stream file, CancellationToken ct)
    {
        var bloodEstablishmentId = currentUser.BloodEstablishmentId
            ?? throw new InvalidInputException("The operation requires a lab technician with a blood establishment.");

        var existing = await db.Donors.AsNoTracking()
            .Select(d => new { d.FirstName, d.LastName, d.DateOfBirth })
            .ToListAsync(ct);
        var identities = existing.Select(d => DonorIdentity.Of(d.FirstName, d.LastName, d.DateOfBirth));

        var result = await parser.ParseAsync(file, bloodEstablishmentId, identities, ct);
        db.Donors.AddRange(result.Donors);
        await db.SaveChangesAsync(ct);
        return result.Summary;
    }
}