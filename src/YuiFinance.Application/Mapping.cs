using YuiFinance.Application.Contracts;
using YuiFinance.Domain.Entities;

namespace YuiFinance.Application;

public static class Mapping
{
    public static CustomerDto ToDto(this Customer c) =>
        new(c.Id, c.FirstName, c.LastName, c.Email, c.Phone, c.CreatedAt, c.UpdatedAt);

    public static AccountDto ToDto(this Account a) =>
        new(a.Id, a.CustomerId, a.AccountNumber, a.Currency, a.Balance, a.Status, a.CreatedAt, a.UpdatedAt);

    public static TransactionDto ToDto(this FinancialTransaction t, Guid? viewedAccountId = null) =>
        new(t.Id, t.TransactionNumber, t.Type, t.Status, t.Amount, t.Currency,
            t.SourceAccountId, t.DestinationAccountId, t.Description, t.FailureCode, t.FailureReason,
            viewedAccountId is null ? null : t.DestinationAccountId == viewedAccountId ? "Credit" : "Debit",
            t.CreatedAt, t.CompletedAt);
}
