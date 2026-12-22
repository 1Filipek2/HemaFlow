namespace HemaFlow.Application;

public sealed class NotFoundException(string entity, int id) : Exception($"{entity} with id {id} does not exist.");

public sealed class ForbiddenException(string message) : Exception(message);

public sealed class StaleVersionException(string entity, int id, uint currentVersion)
    : Exception($"{entity} with id {id} was changed by someone else. Load it again and repeat the change.")
{
    public uint CurrentVersion { get; } = currentVersion;
}

public sealed class BloodUnitTakenException(int bloodRequestId, Exception innerException)
    : Exception($"A blood unit for blood request {bloodRequestId} was taken by someone else. Repeat the allocation.",
        innerException);

public sealed class InvalidCredentialsException() : Exception("The email or password is not correct.");