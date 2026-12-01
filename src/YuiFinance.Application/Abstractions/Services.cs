using YuiFinance.Application.Contracts;

namespace YuiFinance.Application.Abstractions;

public interface ICustomerService
{
    Task<CustomerDto> CreateAsync(CustomerRequest request, CancellationToken ct);
    Task<CustomerDto> UpdateAsync(Guid id, CustomerRequest request, CancellationToken ct);
    Task<CustomerDto> GetAsync(Guid id, CancellationToken ct);
    Task<PagedResult<CustomerDto>> ListAsync(PageQuery query, CancellationToken ct);
}

public interface IAccountService
{
    Task<AccountDto> CreateAsync(Guid customerId, CreateAccountRequest request, CancellationToken ct);
    Task<AccountDto> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<AccountDto>> ListByCustomerAsync(Guid customerId, CancellationToken ct);
    Task<AccountDto> SetStatusAsync(Guid id, SetAccountStatusRequest request, CancellationToken ct);
}

public interface ITransactionService
{
    Task<TransactionOutcome> DepositAsync(DepositRequest request, string? idempotencyKey, CancellationToken ct);
    Task<TransactionOutcome> WithdrawAsync(WithdrawalRequest request, string? idempotencyKey, CancellationToken ct);
    Task<TransactionOutcome> TransferAsync(TransferRequest request, string? idempotencyKey, CancellationToken ct);
    Task<TransactionDto> GetAsync(Guid id, CancellationToken ct);
    Task<TransactionDto> GetByNumberAsync(string transactionNumber, CancellationToken ct);
    Task<PagedResult<TransactionDto>> GetAccountHistoryAsync(Guid accountId, TransactionHistoryQuery query, CancellationToken ct);
}

public interface IReportService
{
    Task<SummaryReportDto> GetSummaryAsync(DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct);
    Task<PeriodicReportDto> GetPeriodicAsync(ReportGranularity granularity, DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct);
    Task<AccountMovementReportDto> GetAccountMovementAsync(Guid accountId, DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct);
    Task<TransactionStatisticsDto> GetStatisticsAsync(DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct);
}
