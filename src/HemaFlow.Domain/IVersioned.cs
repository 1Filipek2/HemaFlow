namespace HemaFlow.Domain;

public interface IVersioned
{
    int Id { get; }
    uint Version { get; }
}