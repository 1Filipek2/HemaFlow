namespace HemaFlow.Domain;

public class BloodEstablishment
{
    private BloodEstablishment(){}

    public BloodEstablishment(string name, string city, string code)
    {
        if (string.IsNullOrWhiteSpace(name)) 
            throw new InvalidInputException("Blood establishment name is required.");
        if (string.IsNullOrWhiteSpace(city))
            throw new InvalidInputException("Blood establishment city is required.");
        if (string.IsNullOrWhiteSpace(code))
            throw new InvalidInputException("Blood establishment code is required.");
        Name = name.Trim();
        City = city.Trim();
        Code = code.Trim().ToUpperInvariant();
    }
    
    public int Id { get; private set; }
    public string Name { get; private set; } = "";
    public string City { get; private set; } = "";
    public string Code { get; private set; } = "";
}