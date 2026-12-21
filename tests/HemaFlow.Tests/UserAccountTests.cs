using HemaFlow.Domain;

namespace HemaFlow.Tests;

public class UserAccountTests
{
    [Fact]
    public void T37_CreateLabTechnicianNormalizesEmailAndBelongsToEstablishmentOnly()
    {
        var account = UserAccount.CreateLabTechnician(" Laborant1.BA@HemaFlow.local ", TestData.EstablishmentB);

        Assert.Equal("laborant1.ba@hemaflow.local", account.Email);
        Assert.Equal(UserRole.LabTechnician, account.Role);
        Assert.Equal(TestData.EstablishmentB, account.BloodEstablishmentId);
        Assert.Null(account.HospitalId);
    }

    [Fact]
    public void T38_CreateHospitalUserBelongsToHospitalOnly()
    {
        var account = UserAccount.CreateHospitalUser("Nemocnica.BA@HemaFlow.local", TestData.HospitalId);

        Assert.Equal("nemocnica.ba@hemaflow.local", account.Email);
        Assert.Equal(UserRole.Hospital, account.Role);
        Assert.Equal(TestData.HospitalId, account.HospitalId);
        Assert.Null(account.BloodEstablishmentId);
    }

    [Fact]
    public void T39_LabTechnicianWithoutEstablishmentIsRejected()
    {
        var ex = Assert.Throws<InvalidInputException>(() =>
            UserAccount.CreateLabTechnician("laborant1.ba@hemaflow.local", 0));

        Assert.Equal("A lab technician must belong to a blood establishment.", ex.Message);
    }

    [Fact]
    public void T39_LabTechnicianWithEstablishmentOneIsAccepted()
    {
        var account = UserAccount.CreateLabTechnician("laborant1.ba@hemaflow.local", 1);

        Assert.Equal(1, account.BloodEstablishmentId);
    }

    [Fact]
    public void T39_HospitalUserWithoutHospitalIsRejected()
    {
        var ex = Assert.Throws<InvalidInputException>(() =>
            UserAccount.CreateHospitalUser("nemocnica.ba@hemaflow.local", 0));

        Assert.Equal("A hospital user must belong to a hospital.", ex.Message);
    }

    [Fact]
    public void T39_HospitalUserWithHospitalOneIsAccepted()
    {
        var account = UserAccount.CreateHospitalUser("nemocnica.ba@hemaflow.local", 1);

        Assert.Equal(1, account.HospitalId);
    }

    [Fact]
    public void T39_EmailWithoutAtSignIsRejected()
    {
        var labTechnician = Assert.Throws<InvalidInputException>(() =>
            UserAccount.CreateLabTechnician("laborant1.hemaflow.local", TestData.EstablishmentA));
        var hospitalUser = Assert.Throws<InvalidInputException>(() =>
            UserAccount.CreateHospitalUser("nemocnica.hemaflow.local", TestData.HospitalId));

        Assert.Equal("A valid email is required.", labTechnician.Message);
        Assert.Equal("A valid email is required.", hospitalUser.Message);
    }

    [Fact]
    public void T39_EmailWithAtSignIsAccepted()
    {
        var account = UserAccount.CreateLabTechnician("a@b", TestData.EstablishmentA);

        Assert.Equal("a@b", account.Email);
    }

    [Fact]
    public void T40_SetPasswordHashKeepsGivenHash()
    {
        var account = UserAccount.CreateLabTechnician("laborant1.ba@hemaflow.local", TestData.EstablishmentA);

        account.SetPasswordHash("AQAAAAIAAYagAAAAEHash");

        Assert.Equal("AQAAAAIAAYagAAAAEHash", account.PasswordHash);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void T40_EmptyOrWhitespacePasswordHashIsRejectedAndOldHashIsKept(string passwordHash)
    {
        var account = UserAccount.CreateLabTechnician("laborant1.ba@hemaflow.local", TestData.EstablishmentA);
        account.SetPasswordHash("AQAAAAIAAYagAAAAEHash");

        var ex = Assert.Throws<InvalidInputException>(() => account.SetPasswordHash(passwordHash));

        Assert.Equal("Password hash is required.", ex.Message);
        Assert.Equal("AQAAAAIAAYagAAAAEHash", account.PasswordHash);
    }
}
