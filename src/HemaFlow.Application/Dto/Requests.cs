using System.ComponentModel.DataAnnotations;
using HemaFlow.Domain;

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

public sealed record RecordDonationRequest(
    [Required] DateOnly? Date,
    [Range(200, 550, ErrorMessage = "Donation volume must be 200 to 550 ml.")] int VolumeMl);

public sealed record RecordTestResultRequest(
    [Required] bool? Passed,
    [StringLength(500)] string? Note);

public sealed record DiscardBloodUnitRequest(
    [Required, StringLength(200, MinimumLength = 3)] string Reason);

public sealed record LoginRequest(
    [Required, EmailAddress, StringLength(200)] string Email,
    [Required, StringLength(100)] string Password);

public sealed record CreateBloodRequest(
    [Required] ComponentType? ComponentType,
    [BloodGroupFormat] string? PatientBloodGroup,
    [Range(1, 20)] int Quantity,
    [Required] Priority? Priority,
    [StringLength(500)] string? Note);

public sealed record UpdateBloodRequest(
    [Required] ComponentType? ComponentType,
    [BloodGroupFormat] string? PatientBloodGroup,
    [Range(1, 20)] int Quantity,
    [Required] Priority? Priority,
    [StringLength(500)] string? Note);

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

public sealed class BloodUnitFilter : Paging
{
    [BloodGroupFormat]
    public string? BloodGroup { get; set; }

    public ComponentType? ComponentType { get; set; }

    public BloodUnitStatus? Status { get; set; }

    public DateOnly? ExpiresBy { get; set; }

    [Sort(SortableList.BloodUnits)]
    public string? Sort { get; set; }
}

public sealed class BloodRequestFilter : Paging
{
    public BloodRequestStatus? Status { get; set; }

    public Priority? Priority { get; set; }

    public ComponentType? ComponentType { get; set; }

    public int? HospitalId { get; set; }

    [Sort(SortableList.BloodRequests)]
    public string? Sort { get; set; }
}