using HemaFlow.Application;
using HemaFlow.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace HemaFlow.Tests;

public sealed class FakeCurrentUser : ICurrentUser
{
    public static readonly FakeCurrentUser LabTechnician = new() { BloodEstablishmentId = TestData.EstablishmentA };
    public static readonly FakeCurrentUser HospitalUser = new() { HospitalId = TestData.HospitalId };
    public static readonly FakeCurrentUser Nobody = new();

    public int? UserId { get; init; }
    public int? BloodEstablishmentId { get; init; }
    public int? HospitalId { get; init; }
}

public sealed class ThrowingDbContext : IHemaFlowDbContext
{
    public const string Message = "Database was used.";

    public DbSet<BloodEstablishment> BloodEstablishments => throw Used();
    public DbSet<Hospital> Hospitals => throw Used();
    public DbSet<Donor> Donors => throw Used();
    public DbSet<Donation> Donations => throw Used();
    public DbSet<BloodUnit> BloodUnits => throw Used();
    public DbSet<BloodRequest> BloodRequests => throw Used();
    public DbSet<UserAccount> UserAccounts => throw Used();
    public DbSet<ChangeEntry> ChangeEntries => throw Used();

    public DatabaseFacade Database => throw Used();
    public ChangeTracker ChangeTracker => throw Used();

    public EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class => throw Used();

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => throw Used();

    private static InvalidOperationException Used() => new(Message);
}

public sealed class FakeVersioned : IVersioned
{
    public int Id { get; init; }
    public uint Version { get; init; }
}
