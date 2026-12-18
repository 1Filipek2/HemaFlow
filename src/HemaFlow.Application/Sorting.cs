using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;

namespace HemaFlow.Application;

public readonly record struct SortOrder(string Field, bool Descending)
{
    public static bool TryParse(string? text, IReadOnlyCollection<string> allowed, out SortOrder sortOrder)
    {
        sortOrder = default;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var t = text.Trim();
        var descending = t.StartsWith('-');
        var name = descending ? t[1..] : t;
        var field = allowed.FirstOrDefault(a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase));
        if (field is null) return false;

        sortOrder = new SortOrder(field, descending);
        return true;
    }

    public static SortOrder ParseOrDefault(string? text, IReadOnlyCollection<string> allowed, SortOrder fallback) =>
        TryParse(text, allowed, out var s) ? s : fallback;

    public override string ToString() => Descending ? $"-{Field}" : Field;
}

public enum SortableList { Donors, BloodRequests, BloodUnits }

public static class SortFields
{
    public static readonly IReadOnlyList<string> Donors = ["lastName", "dateOfBirth", "bloodGroup", "lastDonationDate"];
    public static readonly IReadOnlyList<string> BloodRequests = ["createdAt", "priority", "status"];
    public static readonly IReadOnlyList<string> BloodUnits = ["expiryDate", "bloodGroup", "componentType", "status"];

    public static IReadOnlyList<string> For(SortableList list) => list switch
    {
        SortableList.Donors => Donors,
        SortableList.BloodRequests => BloodRequests,
        _ => BloodUnits,
    };
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class SortAttribute(SortableList list) : ValidationAttribute
{
    public IReadOnlyList<string> Allowed { get; } = SortFields.For(list);

    public override bool IsValid(object? value) =>
        value is null || value is string s && (s.Length == 0 || SortOrder.TryParse(s, Allowed, out _));

    public override string FormatErrorMessage(string name) =>
        $"The {name} field can be {string.Join(", ", Allowed)}; prefix the name with - for descending order.";
}

public static class SortExtensions
{
    public static IOrderedQueryable<T> SortBy<T, TKey>(this IQueryable<T> q, Expression<Func<T, TKey>> key,
        bool descending) =>
        descending ? q.OrderByDescending(key) : q.OrderBy(key);

    public static IOrderedQueryable<T> ThenSortBy<T, TKey>(this IOrderedQueryable<T> q, Expression<Func<T, TKey>> key,
        bool descending) =>
        descending ? q.ThenByDescending(key) : q.ThenBy(key);
}