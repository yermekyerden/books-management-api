using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace BooksManagement.Api.Books;

public static class Isbn
{
    public static string Normalize(string value)
    {
        if (TryNormalize(value, out var normalized))
        {
            return normalized;
        }

        throw new ArgumentException("Invalid ISBN.", nameof(value));
    }

    public static bool TryNormalize(string? value, [NotNullWhen(true)] out string? normalized)
    {
        normalized = null;

        if (value is not { Length: >= 10 and <= 32 })
        {
            return false;
        }

        var isbn = RemoveSeparators(value);

        if (isbn is null)
        {
            return false;
        }

        if (isbn.Length == 10 && IsValidIsbn10(isbn))
        {
            normalized = ConvertToIsbn13(isbn);
            return true;
        }

        if (isbn.Length == 13 && IsValidIsbn13(isbn))
        {
            normalized = isbn;
            return true;
        }

        return false;
    }

    private static string? RemoveSeparators(string value)
    {
        var builder = new StringBuilder();
        var previousWasSeparator = true;

        foreach (var character in value)
        {
            var isSeparator = character is '-' or ' ';

            if (isSeparator)
            {
                if (previousWasSeparator)
                {
                    return null;
                }
            }
            else
            {
                builder.Append(character == 'x' ? 'X' : character);
            }

            previousWasSeparator = isSeparator;
        }

        return previousWasSeparator ? null : builder.ToString();
    }

    private static bool IsValidIsbn10(string value)
    {
        var sum = 0;

        for (var index = 0; index < 9; index++)
        {
            if (!char.IsAsciiDigit(value[index]))
            {
                return false;
            }

            var digit = value[index] - '0';
            var weight = 10 - index;

            sum += digit * weight;
        }

        var checkCharacter = value[9];

        if (checkCharacter == 'X')
        {
            sum += 10;
        }
        else if (char.IsAsciiDigit(checkCharacter))
        {
            sum += checkCharacter - '0';
        }
        else
        {
            return false;
        }

        return sum % 11 == 0;
    }

    private static bool IsValidIsbn13(string value)
    {
        if (
            !value.StartsWith("978", StringComparison.Ordinal)
            && !value.StartsWith("979", StringComparison.Ordinal)
        )
        {
            return false;
        }

        if (value.StartsWith("9790", StringComparison.Ordinal))
        {
            return false;
        }

        if (!value.All(char.IsAsciiDigit))
        {
            return false;
        }

        var expectedCheckDigit = CalculateIsbn13CheckDigit(value[..12]);
        var actualCheckDigit = value[12] - '0';

        return expectedCheckDigit == actualCheckDigit;
    }

    private static string ConvertToIsbn13(string isbn10)
    {
        var isbn = "978" + isbn10[..9];
        var checkDigit = CalculateIsbn13CheckDigit(isbn);

        return isbn + checkDigit;
    }

    private static int CalculateIsbn13CheckDigit(string value)
    {
        var sum = 0;

        for (var index = 0; index < value.Length; index++)
        {
            var digit = value[index] - '0';
            var weight = index % 2 == 0 ? 1 : 3;

            sum += digit * weight;
        }

        return (10 - sum % 10) % 10;
    }
}
