namespace HemaFlow.Domain;

public sealed class InvalidInputException(string message) : Exception(message);