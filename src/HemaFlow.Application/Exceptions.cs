namespace HemaFlow.Application;

public sealed class NotFoundException(string entity, int id) : Exception($"{entity} with id {id} does not exist.");

public sealed class ForbiddenException(string message) : Exception(message);

public sealed class InvalidCredentialsException() : Exception("The email or password is not correct.");