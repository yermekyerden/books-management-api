using BooksManagement.Api.Books;
using Xunit;

namespace BooksManagement.Api.UnitTests.Books;

public sealed class IsbnTests
{
    [Theory]
    [InlineData("9780132350884", "9780132350884")]
    [InlineData("978-0-13-235088-4", "9780132350884")]
    [InlineData("978 0 13 235088 4", "9780132350884")]
    [InlineData("0132350882", "9780132350884")]
    [InlineData("0-13-235088-2", "9780132350884")]
    [InlineData("080442957X", "9780804429573")]
    [InlineData("080442957x", "9780804429573")]
    [InlineData("9791090636071", "9791090636071")]
    public void TryNormalize_WhenIsbnIsValid_ReturnsCanonicalIsbn(string input, string expected)
    {
        var result = Isbn.TryNormalize(input, out var normalized);

        Assert.True(result);
        Assert.Equal(expected, normalized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("-------------------")]
    [InlineData("ABCDEF")]
    [InlineData("123")]
    [InlineData("9780132350885")]
    [InlineData("0132350883")]
    [InlineData("978013235088X")]
    [InlineData("X80442957X")]
    [InlineData("978--0-13-235088-4")]
    [InlineData("-9780132350884")]
    [InlineData("9780132350884-")]
    [InlineData("978/0/13/235088/4")]
    [InlineData("9770132350885")]
    [InlineData("9790000000001")]
    [InlineData("９７８０１３２３５０８８４")]
    public void TryNormalize_WhenIsbnIsInvalid_ReturnsFalse(string? input)
    {
        var result = Isbn.TryNormalize(input, out var normalized);

        Assert.False(result);
        Assert.Null(normalized);
    }

    [Fact]
    public void Normalize_WhenIsbnIsInvalid_ThrowsArgumentException()
    {
        var isbn = "invalid-isbn";

        Assert.Throws<ArgumentException>(() => Isbn.Normalize(isbn));
    }
}
