using HemaFlow.Application.Dto;
using HemaFlow.Domain;
using Microsoft.EntityFrameworkCore;

namespace HemaFlow.Application.Services;

public sealed class BloodEstablishmentService(IHemaFlowDbContext db)
{
    public async Task<IReadOnlyList<BloodEstablishmentResponse>> ListAsync(CancellationToken ct) =>
        await db.BloodEstablishments.AsNoTracking()
            .OrderBy(e => e.Name)
            .Select(e => new BloodEstablishmentResponse(e.Id, e.Name, e.City, e.Code))
            .ToListAsync(ct);

    public async Task<BloodEstablishmentResponse> GetAsync(int id, CancellationToken ct) =>
        await db.BloodEstablishments.AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new BloodEstablishmentResponse(e.Id, e.Name, e.City, e.Code))
            .FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException(nameof(BloodEstablishment), id);
}