using System.Globalization;

namespace YuiFinance.Domain.Common;

/// <summary>Shared monetary invariants. Amounts are decimal end to end (numeric(19,4) in PostgreSQL).</summary>
public static class MoneyRules
{
    public const int Scale = 4;
    public const decimal MaxAmount = 1_000_000_000m;
    public const decimal MaxBalance = 999_999_999_999_999m; // fits numeric(19,4)

    private static readonly HashSet<string> Supported = new(StringComparer.Ordinal) { "TRY", "USD", "EUR", "GBP" };

    public static IReadOnlyCollection<string> SupportedCurrencies => Supported;

    public static bool IsSupportedCurrency(string? currency) => currency is not null && Supported.Contains(currency);

    /// <summary>Returns an error message, or null when the amount is valid.</summary>
    public static string? Validate(decimal amount)
    {
        if (amount <= 0) return "Amount must be greater than zero.";
        if (amount > MaxAmount) return string.Create(CultureInfo.InvariantCulture, $"Amount must not exceed {MaxAmount:0}.");
        if (decimal.Round(amount, Scale) != amount) return $"Amount supports at most {Scale} decimal places.";
        return null;
    }
}
