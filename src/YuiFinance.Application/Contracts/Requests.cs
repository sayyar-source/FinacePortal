using System.ComponentModel.DataAnnotations;
using YuiFinance.Domain.Enums;

namespace YuiFinance.Application.Contracts;

public sealed record CustomerRequest
{
    [Required, StringLength(100)] public string FirstName { get; init; } = string.Empty;
    [Required, StringLength(100)] public string LastName { get; init; } = string.Empty;
    [Required, EmailAddress, StringLength(254)] public string Email { get; init; } = string.Empty;
    [RegularExpression(@"^\+?[0-9 ()\-]{7,20}$", ErrorMessage = "Phone number format is invalid.")]
    public string? Phone { get; init; }
}

public sealed record CreateAccountRequest
{
    /// <summary>ISO 4217 code. Supported: TRY, USD, EUR, GBP.</summary>
    [Required, RegularExpression("^[A-Z]{3}$", ErrorMessage = "Currency must be a 3-letter uppercase ISO code.")]
    public string Currency { get; init; } = string.Empty;
}

public sealed record SetAccountStatusRequest
{
    [Required] public AccountStatus? Status { get; init; }
}

public sealed record DepositRequest
{
    public Guid AccountId { get; init; }
    public decimal Amount { get; init; }
    [StringLength(500)] public string? Description { get; init; }
}

public sealed record WithdrawalRequest
{
    public Guid AccountId { get; init; }
    public decimal Amount { get; init; }
    [StringLength(500)] public string? Description { get; init; }
}

public sealed record TransferRequest
{
    public Guid SourceAccountId { get; init; }
    public Guid DestinationAccountId { get; init; }
    public decimal Amount { get; init; }
    [StringLength(500)] public string? Description { get; init; }
}

public sealed record PageQuery
{
    [Range(1, int.MaxValue)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 20;
}

/// <summary>Date range is [From, To): From inclusive, To exclusive. Values are interpreted as UTC instants.</summary>
public sealed record TransactionHistoryQuery
{
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
    public TransactionType? Type { get; init; }
    public TransactionStatus? Status { get; init; }
    [Range(0, double.MaxValue)] public decimal? MinAmount { get; init; }
    [Range(0, double.MaxValue)] public decimal? MaxAmount { get; init; }
    public TransactionSortField SortBy { get; init; } = TransactionSortField.CreatedAt;
    public SortDirection SortDirection { get; init; } = SortDirection.Desc;
    [Range(1, int.MaxValue)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 20;
}
