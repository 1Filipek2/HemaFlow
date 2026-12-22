using HemaFlow.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace HemaFlow.Application;

public interface IHemaFlowDbContext
{
    DbSet<BloodEstablishment> BloodEstablishments { get; }
    DbSet<Hospital> Hospitals { get; }
    DbSet<Donor> Donors { get; }
    DbSet<Donation> Donations { get; }
    DbSet<BloodUnit> BloodUnits { get; }
    DbSet<BloodRequest> BloodRequests { get; }
    DbSet<UserAccount> UserAccounts { get; }
    DbSet<ChangeEntry> ChangeEntries { get; }

    DatabaseFacade Database { get; }
    ChangeTracker ChangeTracker { get; }
    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}