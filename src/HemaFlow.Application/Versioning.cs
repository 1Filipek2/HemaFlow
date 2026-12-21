using HemaFlow.Domain;

namespace HemaFlow.Application;

public static class Versioning
{
    public static void EnsureVersion(this IVersioned entity, uint expectedVersion)
    {
        if (entity.Version != expectedVersion)
            throw new StaleVersionException(entity.GetType().Name, entity.Id, entity.Version);
    }
}