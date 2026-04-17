using Xunit;
using FluentAssertions;
using LegacyOrderService.Helpers;

namespace LegacyOrderService.Tests.Helpers;

public class InputValidationTests
{
    #region IsValidRequiredInput Tests

    [Theory]
    [InlineData("hello")]
    [InlineData("  valid  ")]
    [InlineData("123")]
    [InlineData("a")]
    public void IsValidRequiredInput_ValidInput_ReturnsTrue(string input)
    {
        // Act
        var result = InputValidator.IsValidRequiredInput(input);

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    [InlineData("\n")]
    public void IsValidRequiredInput_InvalidInput_ReturnsFalse(string? input)
    {
        // Act
        var result = InputValidator.IsValidRequiredInput(input);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region TryParsePositiveInteger Tests

    [Theory]
    [InlineData("1", 1)]
    [InlineData("42", 42)]
    [InlineData("999", 999)]
    public void TryParsePositiveInteger_ValidPositiveInteger_ReturnsTrueWithValue(
        string input, int expected)
    {
        // Act
        var success = InputValidator.TryParsePositiveInteger(input, out int result);

        // Assert
        success.Should().BeTrue();
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("0")]          // Zero is not positive
    [InlineData("-1")]         // Negative
    [InlineData("-999")]       // Negative
    public void TryParsePositiveInteger_ZeroOrNegative_ReturnsFalse(string input)
    {
        // Act
        var success = InputValidator.TryParsePositiveInteger(input, out _);

        // Assert
        success.Should().BeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("12.5")]
    [InlineData("1,000")]
    public void TryParsePositiveInteger_InvalidFormat_ReturnsFalse(string? input)
    {
        // Act
        var success = InputValidator.TryParsePositiveInteger(input, out _);

        // Assert
        success.Should().BeFalse();
    }

    #endregion

    #region NormalizeInput Tests

    [Theory]
    [InlineData("  hello  ", "hello")]
    [InlineData("world", "world")]
    [InlineData("\ttabs\t", "tabs")]
    [InlineData("  spaces  ", "spaces")]
    public void NormalizeInput_TrimsWhitespace(string input, string expected)
    {
        // Act
        var result = InputValidator.NormalizeInput(input);

        // Assert
        result.Should().Be(expected);
    }

    #endregion
}
