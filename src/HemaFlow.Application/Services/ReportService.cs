using HemaFlow.Application.Dto;
using HemaFlow.Domain;
using Microsoft.EntityFrameworkCore;

namespace HemaFlow.Application.Services;

public sealed class ReportService(IHemaFlowDbContext db, ICurrentUser currentUser, TimeProvider time)
{
    public async Task<IReadOnlyList<MonthlyUsage>> GetUsageAsync(DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var toDate = to ?? time.Today();
        if (toDate.Year < 2) throw new InvalidInputException("The 'to' date is too early.");
        var fromDate = from ?? new DateOnly(toDate.Year, toDate.Month, 1).AddMonths(-11);
        if (toDate < fromDate) throw new InvalidInputException("The 'to' date must not be earlier than 'from'.");

        var establishmentId = currentUser.RequireBloodEstablishmentId();
        var issued = db.BloodUnits.AsNoTracking()
            .Where(u => u.Status == BloodUnitStatus.Issued
                        && u.BloodEstablishmentId == establishmentId
                        && u.BloodRequest!.IssueDate >= fromDate
                        && u.BloodRequest.IssueDate <= toDate);

        return await issued
            .GroupBy(u => new
            {
                u.BloodRequest!.HospitalId,
                HospitalName = u.BloodRequest.Hospital.Name,
                u.BloodRequest.IssueDate!.Value.Year,
                u.BloodRequest.IssueDate!.Value.Month,
            })
            .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month).ThenBy(g => g.Key.HospitalName)
            .Select(g => new MonthlyUsage(g.Key.HospitalId, g.Key.HospitalName, g.Key.Year, g.Key.Month, g.Count(),
                g.Sum(u => u.VolumeMl)))
            .ToListAsync(ct);
    }
}