namespace HemaFlow.Domain;

public class UserAccount
{
    private UserAccount() { }

    public int Id { get; private set; }
    public string Email { get; private set; } = "";
    public string PasswordHash { get; private set; } = "";
    public UserRole Role { get; private set; }
    public int? BloodEstablishmentId { get; private set; }
    public int? HospitalId { get; private set; }

    public static UserAccount CreateLabTechnician(string email, int bloodEstablishmentId)
    {
        if (bloodEstablishmentId <= 0)
            throw new InvalidInputException("A lab technician must belong to a blood establishment.");
        return new UserAccount
        {
            Email = NormalizeEmail(email),
            Role = UserRole.LabTechnician,
            BloodEstablishmentId = bloodEstablishmentId,
        };
    }

    public static UserAccount CreateHospitalUser(string email, int hospitalId)
    {
        if (hospitalId <= 0) throw new InvalidInputException("A hospital user must belong to a hospital.");
        return new UserAccount
        {
            Email = NormalizeEmail(email),
            Role = UserRole.Hospital,
            HospitalId = hospitalId,
        };
    }

    public void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash)) throw new InvalidInputException("Password hash is required.");
        PasswordHash = passwordHash;
    }

    public static string NormalizeEmail(string email)
    {
        var normalized = email.Trim().ToLowerInvariant();
        if (!normalized.Contains('@')) throw new InvalidInputException("A valid email is required.");
        return normalized;
    }
}