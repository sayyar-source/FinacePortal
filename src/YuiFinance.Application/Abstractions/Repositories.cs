using YuiFinance.Application.Contracts;
using YuiFinance.Domain.Entities;

namespace YuiFinance.Application.Abstractions;

public interface IUnitOfWork
{
    /// <summary>
    /// Runs <paramref name="work"/> in one database transaction. Transient failures (deadlock, serialization)
    /// are retried with a clean change tracker, so <paramref name="work"/> must be safe to run again.
    /// </summary>
    Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken ct);

    /// <exception cref="Exceptions.UniqueConstraintViolationException"/>
    Task SaveChangesAsync(CancellationToken ct);
}

public interface ICustomerRepository
{
    void Add(Customer customer);
    Task<Customer?> GetByIdAsync(Guid id, bool asNoTracking, CancellationToken ct);
    Task<bool> ExistsAsync(Guid id, CancellationToken ct);
    Task<bool> EmailExistsAsync(string normalizedEmail, Guid? excludeCustomerId, CancellationToken ct);
    Task<PagedResult<Customer>> ListAsync(int page, int pageSize, CancellationToken ct);
}

public interface IAccountRepository
{
    void Add(Account account);
    Task<string> NextAccountNumberAsync(CancellationToken ct);
    Task<Account?> GetByIdAsync(Guid id, bool asNoTracking, CancellationToken ct);
    Task<bool> ExistsAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Account>> ListByCustomerAsync(Guid customerId, CancellationToken ct);

    /// <summary>
    /// SELECT ... FOR UPDATE in a deterministic (id) order. Must be called inside a transaction.
    /// Consistent lock ordering is what makes opposing transfers (A→B and B→A) deadlock-free.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, Account>> LockForUpdateAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
}

public interface ITransactionRepository
{
    void Add(FinancialTransaction transaction);
    Task<FinancialTransaction?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<FinancialTransaction?> GetByNumberAsync(string transactionNumber, CancellationToken ct);
    Task<FinancialTransaction?> GetByIdempotencyKeyAsync(string key, CancellationToken ct);
    Task<PagedResult<FinancialTransaction>> SearchByAccountAsync(Guid accountId, TransactionHistoryQuery query, CancellationToken ct);
}

/// <summary>Read-only aggregate queries; computed inside the database, never in memory.</summary>
public interface IReportQueries
{
    Task<SummaryReportDto> GetSummaryAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct);
    Task<IReadOnlyList<PeriodicReportItemDto>> GetPeriodicAsync(ReportGranularity granularity, DateTimeOffset from, DateTimeOffset to, CancellationToken ct);
    Task<AccountMovementReportDto?> GetAccountMovementAsync(Guid accountId, DateTimeOffset from, DateTimeOffset to, CancellationToken ct);
    Task<TransactionStatisticsDto> GetStatisticsAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct);
}
