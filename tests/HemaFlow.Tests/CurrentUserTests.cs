using HemaFlow.Application;

namespace HemaFlow.Tests;

public class CurrentUserTests
{
    private const string LabTechnicianRequired =
        "The operation requires a lab technician with a blood establishment.";
    private const string HospitalUserRequired = "The operation requires a hospital user.";

    [Fact]
    public void T41_RequireBloodEstablishmentIdReturnsEstablishmentOfLabTechnician()
    {
        Assert.Equal(1, FakeCurrentUser.LabTechnician.RequireBloodEstablishmentId());
    }

    [Fact]
    public void T41_RequireBloodEstablishmentIdRejectsHospitalUser()
    {
        var ex = Assert.Throws<ForbiddenException>(() => FakeCurrentUser.HospitalUser.RequireBloodEstablishmentId());

        Assert.Equal(LabTechnicianRequired, ex.Message);
    }

    [Fact]
    public void T41_RequireBloodEstablishmentIdRejectsNobody()
    {
        var ex = Assert.Throws<ForbiddenException>(() => FakeCurrentUser.Nobody.RequireBloodEstablishmentId());

        Assert.Equal(LabTechnicianRequired, ex.Message);
    }

    [Fact]
    public void T42_RequireHospitalIdReturnsHospitalOfHospitalUser()
    {
        Assert.Equal(1, FakeCurrentUser.HospitalUser.RequireHospitalId());
    }

    [Fact]
    public void T42_RequireHospitalIdRejectsLabTechnician()
    {
        var ex = Assert.Throws<ForbiddenException>(() => FakeCurrentUser.LabTechnician.RequireHospitalId());

        Assert.Equal(HospitalUserRequired, ex.Message);
    }

    [Fact]
    public void T42_RequireHospitalIdRejectsNobody()
    {
        var ex = Assert.Throws<ForbiddenException>(() => FakeCurrentUser.Nobody.RequireHospitalId());

        Assert.Equal(HospitalUserRequired, ex.Message);
    }
}
