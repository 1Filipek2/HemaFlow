namespace HemaFlow.Domain;

public class Hospital
{
    private Hospital() {}

    public Hospital(string name, string city, string code, int bloodEstablishmentId)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidInputException("Hospital name is required.");
        if (string.IsNullOrWhiteSpace(city))
            throw new InvalidInputException("Hospital city is required.");
        if (string.IsNullOrWhiteSpace(code))
            throw new InvalidInputException("Hospital code is required.");
        Name = name.Trim();
        City = city.Trim();
        Code = code.Trim().ToUpperInvariant();
        BloodEstablishmentId = bloodEstablishmentId;
    }
    
    public int Id { get; private set; }
    public string Name { get; private set; } = "";
    public string City { get; private set; } = "";
    public string Code { get; private set; } = "";
    public int BloodEstablishmentId { get; private set; }
    public BloodEstablishment BloodEstablishment { get; private set; } = null!;
}