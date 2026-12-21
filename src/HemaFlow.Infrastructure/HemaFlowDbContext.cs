using HemaFlow.Application;
using HemaFlow.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HemaFlow.Infrastructure;

public sealed class HemaFlowDbContext(DbContextOptions<HemaFlowDbContext> options) : DbContext(options), IHemaFlowDbContext
{
    public DbSet<BloodEstablishment> BloodEstablishments => Set<BloodEstablishment>();
    public DbSet<Hospital> Hospitals => Set<Hospital>();
    public DbSet<Donor> Donors => Set<Donor>();
    public DbSet<Donation> Donations => Set<Donation>();
    public DbSet<BloodUnit> BloodUnits => Set<BloodUnit>();
    public DbSet<BloodRequest> BloodRequests => Set<BloodRequest>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<BloodEstablishment>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.City).HasMaxLength(100);
            e.Property(x => x.Code).HasMaxLength(20);
            e.HasIndex(x => x.Code).IsUnique();
        });

        b.Entity<Hospital>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.City).HasMaxLength(100);
            e.Property(x => x.Code).HasMaxLength(20);
            e.HasIndex(x => x.Code).IsUnique();
            e.HasOne(x => x.BloodEstablishment).WithMany().HasForeignKey(x => x.BloodEstablishmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Donor>(e =>
        {
            e.Property(x => x.FirstName).HasMaxLength(100);
            e.Property(x => x.LastName).HasMaxLength(100);
            e.Property(x => x.Email).HasMaxLength(200);
            MapBloodGroup(e.ComplexProperty(x => x.BloodGroup));
            e.Property(x => x.Version).IsRowVersion();
            e.HasOne(x => x.BloodEstablishment).WithMany().HasForeignKey(x => x.BloodEstablishmentId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Donations).WithOne(d => d.Donor).HasForeignKey(d => d.DonorId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.LastName);
            e.HasIndex(x => new { x.FirstName, x.LastName, x.DateOfBirth }).IsUnique();
        });

        b.Entity<Donation>(e =>
        {
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.TestNote).HasMaxLength(500);
            e.Property(x => x.Version).IsRowVersion();
            e.HasOne(x => x.BloodEstablishment).WithMany().HasForeignKey(x => x.BloodEstablishmentId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Units).WithOne(u => u.Donation).HasForeignKey(u => u.DonationId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.DonorId, x.Date });
            e.HasIndex(x => new { x.BloodEstablishmentId, x.Status });
        });

        b.Entity<BloodUnit>(e =>
        {
            e.Property(x => x.ComponentType).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.DiscardReason).HasMaxLength(200);
            MapBloodGroup(e.ComplexProperty(x => x.BloodGroup));
            e.Property(x => x.Version).IsRowVersion();
            e.HasOne(x => x.BloodEstablishment).WithMany().HasForeignKey(x => x.BloodEstablishmentId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.BloodEstablishmentId, x.Status, x.ComponentType, x.ExpiryDate });
        });

        b.Entity<BloodRequest>(e =>
        {
            e.Property(x => x.ComponentType).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Priority).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.HoldReason).HasConversion<string?>().HasMaxLength(30);
            e.Property(x => x.Note).HasMaxLength(500);
            e.Property(x => x.PatientAboGroup).HasConversion<string?>().HasMaxLength(10);
            e.Ignore(x => x.PatientBloodGroup);
            e.Property(x => x.Version).IsRowVersion();
            e.HasOne(x => x.Hospital).WithMany().HasForeignKey(x => x.HospitalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.BloodEstablishment).WithMany().HasForeignKey(x => x.BloodEstablishmentId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Units).WithOne(u => u.BloodRequest).HasForeignKey(u => u.BloodRequestId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.HospitalId, x.Status });
            e.HasIndex(x => new { x.BloodEstablishmentId, x.Status, x.Priority, x.CreatedAt });
        });

        b.Entity<UserAccount>(e =>
        {
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.PasswordHash).HasMaxLength(200);
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Email).IsUnique();
            e.HasOne<BloodEstablishment>().WithMany().HasForeignKey(x => x.BloodEstablishmentId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Hospital>().WithMany().HasForeignKey(x => x.HospitalId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void MapBloodGroup(ComplexPropertyBuilder<BloodGroup> c) =>
        c.Property(x => x.Abo).HasConversion<string>().HasMaxLength(10);
}