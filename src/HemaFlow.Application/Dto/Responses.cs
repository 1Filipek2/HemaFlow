namespace HemaFlow.Application.Dto;

public sealed record BloodEstablishmentResponse(int Id, string Name, string City, string Code);

public sealed record HospitalResponse(int Id, string Name, string City, string Code, int BloodEstablishmentId);