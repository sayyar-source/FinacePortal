using YuiFinance.Domain.Enums;

namespace YuiFinance.Application.Contracts;

public sealed record CustomerDto(
    Guid Id, string FirstName, string LastName, string Email, string? Phone,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record AccountDto(
    Guid Id, Guid CustomerId, string AccountNumber, string Currency, decimal Balance,
    AccountStatus Status, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

/// <param name="Direction">"Credit" or "Debit" from the viewed account's perspective; only set in account history.</param>
public sealed record TransactionDto(
    Guid Id, string TransactionNumber, TransactionType Type, TransactionStatus Status,
    decimal Amount, string Currency, Guid? SourceAccountId, Guid? DestinationAccountId,
    string? Description, string? FailureCode, string? FailureReason, string? Direction,
    DateTimeOffset CreatedAt, DateTimeOffset? CompletedAt);

public sealed record TransactionOutcome(TransactionDto Transaction, bool IsReplay);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, long TotalCount)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public PagedResult<TOut> Map<TOut>(Func<T, TOut> map) =>
        new(Items.Select(map).ToList(), Page, PageSize, TotalCount);
}
