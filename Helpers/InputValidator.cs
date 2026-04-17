namespace LegacyOrderService.Helpers;

public static class InputValidator
{
    /// <summary>
    /// Validates that input is not null, empty, or whitespace.
    /// </summary>
    public static bool IsValidRequiredInput(string? input)
    {
        return !string.IsNullOrWhiteSpace(input);
    }

    /// <summary>
    /// Tries to parse input as a positive integer.
    /// </summary>
    public static bool TryParsePositiveInteger(string? input, out int result)
    {
        result = 0;

        if (string.IsNullOrWhiteSpace(input))
            return false;

        if (!int.TryParse(input, out result))
            return false;

        return result > 0;
    }

    /// <summary>
    /// Trims and normalizes valid input.
    /// </summary>
    public static string NormalizeInput(string input)
    {
        return input.Trim();
    }
}
