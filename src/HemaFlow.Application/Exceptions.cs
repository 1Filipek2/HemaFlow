namespace HemaFlow.Application;

public sealed class NotFoundException(string entity, int id) : Exception($"{entity} with id {id} does not exist.");