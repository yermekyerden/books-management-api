using System.ComponentModel.DataAnnotations;
using BooksManagement.Api.Books;

namespace BooksManagement.Api.Contracts.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class ValidIsbnAttribute()
    : ValidationAttribute("The ISBN must be a valid ISBN-10 or ISBN-13.")
{
    public bool RequireCanonical { get; set; }

    public override bool IsValid(object? value)
    {
        if (value is null)
        {
            return true;
        }

        if (value is not string isbn)
        {
            return false;
        }

        if (!Isbn.TryNormalize(isbn, out var normalized))
        {
            return false;
        }

        return !RequireCanonical || isbn == normalized;
    }
}
