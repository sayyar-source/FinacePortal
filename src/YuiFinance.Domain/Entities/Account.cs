using YuiFinance.Domain.Common;
using YuiFinance.Domain.Enums;

namespace YuiFinance.Domain.Entities;

public sealed class Account
{
    private Account() { } // EF Core

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public string AccountNumber { get; private set; } = null!;
    public string Currency { get; private set; } = null!;
    public decimal Balance { get; private set; }
    public AccountStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Accounts always open empty; money enters only through auditable deposits.</summary>
    public static Account Open(Guid customerId, string currency, string accountNumber, DateTimeOffset now) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            CustomerId = customerId,
            AccountNumber = accountNumber,
            Currency = currency,
            Balance = 0m,
            Status = AccountStatus.Active,
            CreatedAt = now,
            UpdatedAt = now
        };

    public Result CanDebit(decimal amount)
    {
        if (Status != AccountStatus.Active) return Result.Failure(DomainErrors.AccountInactive(Id));
        if (Balance < amount) return Result.Failure(DomainErrors.InsufficientFunds(Id));
        return Result.Success;
    }

    public Result CanCredit(decimal amount)
    {
        if (Status != AccountStatus.Active) return Result.Failure(DomainErrors.AccountInactive(Id));
        if (Balance + amount > MoneyRules.MaxBalance) return Result.Failure(DomainErrors.BalanceLimit(Id));
        return Result.Success;
    }

    public void Debit(decimal amount, DateTimeOffset now)
    {
        var check = CanDebit(amount);
        if (check.IsFailure) throw new InvalidOperationException(check.Error!.Message);
        Balance -= amount;
        UpdatedAt = now;
    }

    public void Credit(decimal amount, DateTimeOffset now)
    {
        var check = CanCredit(amount);
        if (check.IsFailure) throw new InvalidOperationException(check.Error!.Message);
        Balance += amount;
        UpdatedAt = now;
    }

    public void SetStatus(AccountStatus status, DateTimeOffset now)
    {
        if (Status == status) return;
        Status = status;
        UpdatedAt = now;
    }
}
