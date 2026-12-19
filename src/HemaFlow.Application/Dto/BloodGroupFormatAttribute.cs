using System.ComponentModel.DataAnnotations;
using HemaFlow.Domain;

namespace HemaFlow.Application.Dto;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class BloodGroupFormatAttribute()
    : ValidationAttribute("The {0} field must be a blood group: O-, O+, A-, A+, B-, B+, AB- or AB+.")
{
    public override bool IsValid(object? value) =>
        value is null || value is string s && (s.Length == 0 || BloodGroup.TryParse(s, out _));
}