using HemaFlow.Application.Dto;
using Microsoft.EntityFrameworkCore;

namespace HemaFlow.Application.Services;

public sealed class HospitalService(IHemaFlowDbContext db)
{
    public async Task<IReadOnlyList<HospitalResponse>> ListAsync(CancellationToken ct) =>
        await db.Hospitals.AsNoTracking()
            .OrderBy(h => h.Name)
            .Select(h => new HospitalResponse(h.Id, h.Name, h.City, h.Code, h.BloodEstablishmentId))
            .ToListAsync(ct);
}