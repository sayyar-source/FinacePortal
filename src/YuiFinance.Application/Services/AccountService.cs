using YuiFinance.Application.Abstractions;
using YuiFinance.Application.Contracts;
using YuiFinance.Application.Exceptions;
using YuiFinance.Domain.Common;
using YuiFinance.Domain.Entities;

namespace YuiFinance.Application.Services;

public sealed class AccountService(
    IAccountRepository accounts, ICustomerRepository customers, IUnitOfWork uow, TimeProvider clock) : IAccountService
{
    public async Task<AccountDto> CreateAsync(Guid customerId, CreateAccountRequest request, CancellationToken ct)
    {
        if (!MoneyRules.IsSupportedCurrency(request.Currency))
            throw new RequestValidationException(nameof(request.Currency),
                $"Unsupported currency. Supported: {string.Join(", ", MoneyRules.SupportedCurrencies.Order())}.");

        if (!await customers.ExistsAsync(customerId, ct)) throw new NotFoundException("Customer", customerId);

        var number = await accounts.NextAccountNumberAsync(ct);
        var account = Account.Open(customerId, request.Currency, number, clock.GetUtcNow());
        accounts.Add(account);
        await uow.SaveChangesAsync(ct);
        return account.ToDto();
    }

    public async Task<AccountDto> GetAsync(Guid id, CancellationToken ct)
    {
        var account = await accounts.GetByIdAsync(id, asNoTracking: true, ct) ?? throw new NotFoundException("Account", id);
        return account.ToDto();
    }

    public async Task<IReadOnlyList<AccountDto>> ListByCustomerAsync(Guid customerId, CancellationToken ct)
    {
        if (!await customers.ExistsAsync(customerId, ct)) throw new NotFoundException("Customer", customerId);
        return (await accounts.ListByCustomerAsync(customerId, ct)).Select(a => a.ToDto()).ToList();
    }

    public async Task<AccountDto> SetStatusAsync(Guid id, SetAccountStatusRequest request, CancellationToken ct)
    {
        var account = await accounts.GetByIdAsync(id, asNoTracking: false, ct) ?? throw new NotFoundException("Account", id);
        account.SetStatus(request.Status!.Value, clock.GetUtcNow()); // EF writes only the changed columns, never the balance
        await uow.SaveChangesAsync(ct);
        return account.ToDto();
    }
}
