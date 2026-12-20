using HemaFlow.Application.Dto;
using HemaFlow.Domain;
using Microsoft.EntityFrameworkCore;

namespace HemaFlow.Application.Services;

public sealed class ReportService(IHemaFlowDbContext db, ICurrentUser currentUser, TimeProvider time)
{
    public async Task<IReadOnlyList<MonthlyUsage>> GetUsageAsync(DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var today = time.Today();
        var fromDate = from ?? new DateOnly(today.Year, today.Month, 1).AddMonths(-11);
        var toDate = to ?? today;
        if (toDate < fromDate) throw new InvalidInputException("The 'to' date must not be earlier than 'from'.");

        var issued = db.BloodUnits.AsNoTracking()
            .Where(u => u.Status == BloodUnitStatus.Issued
                        && u.BloodRequest!.IssueDate >= fromDate
                        && u.BloodRequest.IssueDate <= toDate);
        if (currentUser.BloodEstablishmentId is { } establishmentId)
            issued = issued.Where(u => u.BloodEstablishmentId == establishmentId);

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