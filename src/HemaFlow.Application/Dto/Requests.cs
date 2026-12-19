using System.ComponentModel.DataAnnotations;

namespace HemaFlow.Application.Dto;

public sealed record RegisterDonorRequest(
    [Required, StringLength(100, MinimumLength = 1)] string FirstName,
    [Required, StringLength(100, MinimumLength = 1)] string LastName,
    [Required] DateOnly? DateOfBirth,
    [Required, BloodGroupFormat] string BloodGroup,
    [EmailAddress, StringLength(200)] string? Email);

public sealed record UpdateDonorRequest(
    [Required, StringLength(100, MinimumLength = 1)] string FirstName,
    [Required, StringLength(100, MinimumLength = 1)] string LastName,
    [Required] DateOnly? DateOfBirth,
    [Required, BloodGroupFormat] string BloodGroup,
    [EmailAddress, StringLength(200)] string? Email);

public sealed class DonorFilter : Paging
{
    [StringLength(100)]
    public string? Search { get; set; }

    [BloodGroupFormat]
    public string? BloodGroup { get; set; }

    public int? BloodEstablishmentId { get; set; }

    public bool? Eligible { get; set; }

    [Sort(SortableList.Donors)]
    public string? Sort { get; set; }
}