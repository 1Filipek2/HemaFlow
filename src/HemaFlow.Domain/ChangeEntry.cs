namespace HemaFlow.Domain;

public class ChangeEntry
{
    private readonly List<FieldChange> _changes = [];

    private ChangeEntry() { }

    public int Id { get; private set; }
    public string EntityName { get; private set; } = "";
    public int EntityId { get; private set; }
    public ChangeAction Action { get; private set; }
    public int ChangedByUserId { get; private set; }
    public UserAccount ChangedByUser { get; private set; } = null!;
    public DateTimeOffset ChangedAt { get; private set; }
    public IReadOnlyList<FieldChange> Changes => _changes;

    public static ChangeEntry Create(string entityName, int entityId, ChangeAction action, int changedByUserId,
        DateTimeOffset now, IEnumerable<FieldChange> changes)
    {
        if (entityId <= 0) throw new InvalidInputException("A change entry must belong to a saved record.");
        if (changedByUserId <= 0) throw new InvalidInputException("A change entry must have a user.");
        var entry = new ChangeEntry
        {
            EntityName = entityName,
            EntityId = entityId,
            Action = action,
            ChangedByUserId = changedByUserId,
            ChangedAt = now,
        };
        entry._changes.AddRange(changes);
        return entry;
    }
}