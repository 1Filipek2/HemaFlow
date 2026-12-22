using HemaFlow.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;

namespace HemaFlow.Infrastructure;

internal sealed class PendingChange
{
    private readonly EntityEntry _entry;
    private readonly ChangeAction _action;
    private readonly List<(PropertyEntry Property, object? OldValue)> _fields;

    private PendingChange(EntityEntry entry)
    {
        _entry = entry;
        _action = entry.State switch
        {
            EntityState.Added => ChangeAction.Created,
            EntityState.Deleted => ChangeAction.Deleted,
            _ => ChangeAction.Updated,
        };
        _fields = AllProperties(entry)
            .Where(p => _action != ChangeAction.Updated || p.IsModified)
            .Select(p => (p, _action == ChangeAction.Created ? null : p.OriginalValue))
            .ToList();
    }

    public static List<PendingChange> Collect(ChangeTracker tracker) =>
        tracker.Entries()
            .Where(e => e.Entity is Donor or Donation or BloodUnit or BloodRequest)
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(e => new PendingChange(e))
            .ToList();

    public ChangeEntry ToEntry(int userId, DateTimeOffset now) =>
        ChangeEntry.Create(_entry.Metadata.ClrType.Name, (int)_entry.Property("Id").CurrentValue!, _action, userId, now,
            _fields.Select(f => FieldChange.Of(NameOf(f.Property), f.OldValue,
                    _action == ChangeAction.Deleted ? null : f.Property.CurrentValue))
                .Where(c => c.OldValue != c.NewValue));

    private static IEnumerable<PropertyEntry> AllProperties(EntityEntry entry) =>
        entry.Properties.Concat(entry.ComplexProperties.SelectMany(c => c.Properties))
            .Where(p => !p.Metadata.IsPrimaryKey() && !p.Metadata.IsConcurrencyToken);

    private static string NameOf(PropertyEntry property) =>
        property.Metadata.DeclaringType is IComplexType complexType
            ? $"{complexType.ComplexProperty.Name}.{property.Metadata.Name}"
            : property.Metadata.Name;
}