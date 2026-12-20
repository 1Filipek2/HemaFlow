using System.Globalization;
using System.Text;
using HemaFlow.Application.Dto;
using HemaFlow.Application.Import;
using HemaFlow.Domain;
using Microsoft.Extensions.Time.Testing;

namespace HemaFlow.Tests;

public class DonorImportTests
{
    private const string Header = "firstName;lastName;dateOfBirth;bloodGroup;email";
    private const string JanaRow = "Jana;Kovacova;1990-05-20;A+;jana@example.com";
    private const string PeterRow = "Peter;Novak;1985-03-15;O-;peter@example.com";

    [Fact]
    public async Task T11_BadRowsAreReportedAndGoodRowsAreImported()
    {
        var result = await Parse([
            Header,
            "Jana;Kovacova;1990-05-20;AB-;jana@example.com",
            "",
            "Eva;Hraskova;1991-01-01;C+;eva@example.com",
            "Adam;Mlady;2009-06-01;A+;adam@example.com",
            "Igor;Kratky;1980-01-01",
            PeterRow]);

        Assert.Equal(6, result.Summary.Processed);
        Assert.Equal(2, result.Summary.Imported);
        Assert.Equal(4, result.Summary.Rejected);
        Assert.Equal(new[]
        {
            new ImportError(3, "The row is empty."),
            new ImportError(4, "Invalid blood group 'C+'."),
            new ImportError(5, "The donor is 17 years old, allowed is 18 to 65."),
            new ImportError(6, "Expected 5 columns, the row has 3."),
        }, result.Summary.Errors);
        Assert.Equal(2, result.Donors.Count);
        Assert.Equal("Jana", result.Donors[0].FirstName);
        Assert.Equal("Kovacova", result.Donors[0].LastName);
        Assert.Equal(new DateOnly(1990, 5, 20), result.Donors[0].DateOfBirth);
        Assert.Equal(new BloodGroup(AboGroup.AB, false), result.Donors[0].BloodGroup);
        Assert.Equal("jana@example.com", result.Donors[0].Email);
        Assert.Equal(TestData.EstablishmentB, result.Donors[0].BloodEstablishmentId);
        Assert.Equal("Peter", result.Donors[1].FirstName);
        Assert.Equal("Novak", result.Donors[1].LastName);
    }

    [Theory]
    [InlineData("name;surname;born;group;mail")]
    [InlineData("lastName;firstName;dateOfBirth;bloodGroup;email")]
    public async Task T11b_WrongHeaderIsRejected(string header)
    {
        var ex = await Assert.ThrowsAsync<InvalidInputException>(() => Parse([header, JanaRow]));

        Assert.Equal("The first line of the file must be 'firstName;lastName;dateOfBirth;bloodGroup;email'.",
            ex.Message);
    }

    [Fact]
    public async Task T11b_EmptyFileIsRejected()
    {
        await Assert.ThrowsAsync<InvalidInputException>(() => Parse([]));
    }

    [Theory]
    [InlineData("firstName;lastName;dateOfBirth;bloodGroup;email")]
    [InlineData("  FIRSTNAME;lastname;DateOfBirth;BLOODGROUP;Email  ")]
    public async Task T11b_HeaderInAnyLetterCaseWithSpacesAroundIsAccepted(string header)
    {
        var result = await Parse([header, JanaRow]);

        Assert.Equal("Jana", Assert.Single(result.Donors).FirstName);
        Assert.Empty(result.Summary.Errors);
    }

    [Fact]
    public async Task T11b_FileWithOnlyHeaderImportsNothing()
    {
        var result = await Parse([Header]);

        Assert.Equal(0, result.Summary.Processed);
        Assert.Equal(0, result.Summary.Imported);
        Assert.Equal(0, result.Summary.Rejected);
        Assert.Empty(result.Summary.Errors);
        Assert.Empty(result.Donors);
    }

    [Fact]
    public async Task T11c_MapDelegateGetsSplitColumns()
    {
        var rows = await Collect(CsvReader.ReadAsync(Csv("a;b;c", "1;;x y"), "a;b;c", columns => columns,
            CancellationToken.None));

        var row = Assert.Single(rows);
        Assert.Equal(new[] { "1", "", "x y" }, row.Value);
        Assert.Null(row.Error);
    }

    [Fact]
    public async Task T11c_FormatExceptionOfMapDelegateIsErrorOfThatRowOnly()
    {
        var rows = await Collect(CsvReader.ReadAsync(Csv("a;b", "1;2", "x;5", "10;20"), "a;b", Sum,
            CancellationToken.None));

        Assert.Equal(new[]
        {
            new CsvRow<int>(2, 3, null),
            new CsvRow<int>(3, 0, "The input string 'x' was not in a correct format."),
            new CsvRow<int>(4, 30, null),
        }, rows);
    }

    [Fact]
    public async Task T11d_CancellationAfterFirstRowStopsReading()
    {
        using var cancellation = new CancellationTokenSource();
        var mapped = new List<string>();
        await using var rows = CsvReader.ReadAsync(Csv("a;b", "1;2", "3;4", "5;6"), "a;b", columns =>
        {
            mapped.Add(columns[0]);
            return Sum(columns);
        }, cancellation.Token).GetAsyncEnumerator();

        Assert.True(await rows.MoveNextAsync());
        Assert.Equal(new CsvRow<int>(2, 3, null), rows.Current);
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await rows.MoveNextAsync());
        Assert.Equal(new[] { "1" }, mapped);
    }

    [Fact]
    public async Task T11d_WithoutCancellationAllRowsAreRead()
    {
        using var cancellation = new CancellationTokenSource();

        var rows = await Collect(CsvReader.ReadAsync(Csv("a;b", "1;2", "3;4", "5;6"), "a;b", Sum,
            cancellation.Token));

        Assert.Equal(new[] { 3, 7, 11 }, rows.Select(r => r.Value));
    }

    [Fact]
    public async Task T11d_ParseWithCancelledTokenIsStopped()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            CreateParser().ParseAsync(Csv(Header, JanaRow), TestData.EstablishmentB, [], new CancellationToken(true)));
    }

    [Fact]
    public async Task T11d_ParseWithoutCancellationIsFinished()
    {
        var result = await CreateParser().ParseAsync(Csv(Header, JanaRow), TestData.EstablishmentB, [],
            new CancellationToken(false));

        Assert.Equal("Jana", Assert.Single(result.Donors).FirstName);
    }

    [Theory]
    [InlineData(100, 8)]
    [InlineData(8, 100)]
    public async Task T11e_NameWith100CharactersIsAccepted(int firstNameLength, int lastNameLength)
    {
        var result = await Parse([Header, RowWithNameLengths(firstNameLength, lastNameLength)]);

        var donor = Assert.Single(result.Donors);
        Assert.Equal(firstNameLength, donor.FirstName.Length);
        Assert.Equal(lastNameLength, donor.LastName.Length);
        Assert.Empty(result.Summary.Errors);
    }

    [Theory]
    [InlineData(101, 8)]
    [InlineData(8, 101)]
    public async Task T11e_NameWith101CharactersIsRejected(int firstNameLength, int lastNameLength)
    {
        var result = await Parse([Header, RowWithNameLengths(firstNameLength, lastNameLength)]);

        AssertOnlyError(result, 2, "A name can have at most 100 characters.");
    }

    [Fact]
    public async Task T11e_ExistingDateInIsoFormatIsAccepted()
    {
        var result = await Parse([Header, "Jana;Kovacova;1990-02-28;A+;jana@example.com"]);

        Assert.Equal(new DateOnly(1990, 2, 28), Assert.Single(result.Donors).DateOfBirth);
        Assert.Empty(result.Summary.Errors);
    }

    [Theory]
    [InlineData("1990-02-30", "Invalid date of birth '1990-02-30', expected format yyyy-MM-dd.")]
    [InlineData("28.02.1990", "Invalid date of birth '28.02.1990', expected format yyyy-MM-dd.")]
    public async Task T11e_InvalidDateIsRejected(string dateOfBirth, string expectedReason)
    {
        var result = await Parse([Header, $"Jana;Kovacova;{dateOfBirth};A+;jana@example.com"]);

        AssertOnlyError(result, 2, expectedReason);
    }

    [Theory]
    [InlineData("", null)]
    [InlineData("jana@example.com", "jana@example.com")]
    public async Task T11e_EmptyOrValidEmailIsAccepted(string email, string? expectedEmail)
    {
        var result = await Parse([Header, $"Jana;Kovacova;1990-05-20;A+;{email}"]);

        Assert.Equal(expectedEmail, Assert.Single(result.Donors).Email);
        Assert.Empty(result.Summary.Errors);
    }

    [Fact]
    public async Task T11e_InvalidEmailIsRejected()
    {
        var result = await Parse([Header, "Jana;Kovacova;1990-05-20;A+;nomail"]);

        AssertOnlyError(result, 2, "Invalid email.");
    }

    [Fact]
    public async Task T11e_SlovakLettersAreAccepted()
    {
        var result = await Parse([Header, "Žofia;Čierna;1990-05-20;A+;zofia@example.com"]);

        var donor = Assert.Single(result.Donors);
        Assert.Equal("Žofia", donor.FirstName);
        Assert.Equal("Čierna", donor.LastName);
        Assert.Empty(result.Summary.Errors);
    }

    [Fact]
    public async Task T11e_ReplacementCharacterIsRejected()
    {
        var result = await Parse([Header, "\uFFFDofia;Čierna;1990-05-20;A+;zofia@example.com"]);

        AssertOnlyError(result, 2, "The row is not valid UTF-8 text.");
    }

    [Theory]
    [InlineData("2008-12-01", 18)]
    [InlineData("1960-12-02", 65)]
    public async Task T11f_DonorWithinAgeLimitsOnImportDayIsAccepted(string dateOfBirth, int expectedAge)
    {
        var result = await Parse([Header, $"Jana;Kovacova;{dateOfBirth};A+;jana@example.com"]);

        var donor = Assert.Single(result.Donors);
        Assert.Equal(TestData.Date(dateOfBirth), donor.DateOfBirth);
        Assert.Equal(expectedAge, donor.AgeOn(TestData.Today));
        Assert.Empty(result.Summary.Errors);
    }

    [Theory]
    [InlineData("2008-12-02", "The donor is 17 years old, allowed is 18 to 65.")]
    [InlineData("1960-12-01", "The donor is 66 years old, allowed is 18 to 65.")]
    public async Task T11f_DonorOutsideAgeLimitsOnImportDayIsRejected(string dateOfBirth, string expectedReason)
    {
        var result = await Parse([Header, $"Jana;Kovacova;{dateOfBirth};A+;jana@example.com"]);

        AssertOnlyError(result, 2, expectedReason);
    }

    [Theory]
    [InlineData("Jana", "Kovacova")]
    [InlineData("JANA", "kovacova")]
    public async Task T16_ExistingDonorIsRejectedInAnyLetterCase(string firstName, string lastName)
    {
        var existing = DonorIdentity.Of("Jana", "Kovacova", TestData.Date("1990-05-20"));

        var result = await Parse([Header, $"{firstName};{lastName};1990-05-20;A+;jana@example.com"], existing);

        AssertOnlyError(result, 2, "The donor already exists.");
    }

    [Fact]
    public async Task T16_DonorTwiceInFileIsImportedOnce()
    {
        var result = await Parse([Header, JanaRow, "JANA;KOVACOVA;1990-05-20;A+;other@example.com"]);

        Assert.Equal("jana@example.com", Assert.Single(result.Donors).Email);
        Assert.Equal(new[] { new ImportError(3, "The donor already exists.") }, result.Summary.Errors);
        Assert.Equal(2, result.Summary.Processed);
        Assert.Equal(1, result.Summary.Imported);
        Assert.Equal(1, result.Summary.Rejected);
    }

    [Fact]
    public async Task T16_SameNameWithOtherDateOfBirthIsAccepted()
    {
        var existing = DonorIdentity.Of("Jana", "Kovacova", TestData.Date("1990-05-20"));

        var result = await Parse([
            Header,
            "Jana;Kovacova;1990-05-21;A+;jana@example.com",
            "Jana;Kovacova;1990-05-22;A+;jana@example.com"], existing);

        Assert.Equal(new[] { new DateOnly(1990, 5, 21), new DateOnly(1990, 5, 22) },
            result.Donors.Select(d => d.DateOfBirth));
        Assert.Empty(result.Summary.Errors);
    }

    private static DonorCsvParser CreateParser() => new(new FakeTimeProvider(TestData.Now), TestData.Settings);

    private static Task<DonorCsvResult> Parse(string[] lines, params DonorIdentity[] existingDonors) =>
        CreateParser().ParseAsync(Csv(lines), TestData.EstablishmentB, existingDonors, CancellationToken.None);

    private static MemoryStream Csv(params string[] lines) =>
        new(Encoding.UTF8.GetBytes(string.Join("\r\n", lines)));

    private static string RowWithNameLengths(int firstNameLength, int lastNameLength) =>
        $"{new string('a', firstNameLength)};{new string('b', lastNameLength)};1990-05-20;A+;jana@example.com";

    private static int Sum(string[] columns) =>
        int.Parse(columns[0], CultureInfo.InvariantCulture) + int.Parse(columns[1], CultureInfo.InvariantCulture);

    private static async Task<List<CsvRow<T>>> Collect<T>(IAsyncEnumerable<CsvRow<T>> source)
    {
        var rows = new List<CsvRow<T>>();
        await foreach (var row in source) rows.Add(row);
        return rows;
    }

    private static void AssertOnlyError(DonorCsvResult result, int expectedLine, string expectedReason)
    {
        Assert.Empty(result.Donors);
        Assert.Equal(new[] { new ImportError(expectedLine, expectedReason) }, result.Summary.Errors);
        Assert.Equal(1, result.Summary.Processed);
        Assert.Equal(0, result.Summary.Imported);
        Assert.Equal(1, result.Summary.Rejected);
    }
}
