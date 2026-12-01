namespace YuiFinance.Domain.Common;

public static class DomainErrors
{
    public const string AccountInactiveCode = "ACCOUNT_INACTIVE";
    public const string InsufficientFundsCode = "INSUFFICIENT_FUNDS";
    public const string CurrencyMismatchCode = "CURRENCY_MISMATCH";
    public const string BalanceLimitCode = "BALANCE_LIMIT_EXCEEDED";

    public static Error AccountInactive(Guid accountId) =>
        new(AccountInactiveCode, $"Account {accountId} is not active.");

    public static Error InsufficientFunds(Guid accountId) =>
        new(InsufficientFundsCode, $"Account {accountId} has insufficient funds.");

    public static Error CurrencyMismatch() =>
        new(CurrencyMismatchCode, "Source and destination accounts use different currencies.");

    public static Error BalanceLimit(Guid accountId) =>
        new(BalanceLimitCode, $"Account {accountId} would exceed the maximum allowed balance.");
}
