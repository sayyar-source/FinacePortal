using Microsoft.Extensions.Logging;
using YuiFinance.Application.Abstractions;
using YuiFinance.Application.Contracts;
using YuiFinance.Application.Exceptions;
using YuiFinance.Domain.Common;
using YuiFinance.Domain.Entities;
using YuiFinance.Domain.Enums;

namespace YuiFinance.Application.Services;

public sealed class TransactionService(
    IAccountRepository accounts,
    ITransactionRepository transactions,
    IUnitOfWork uow,
    TimeProvider clock,
    ILogger<TransactionService> logger) : ITransactionService
{
    private const int MaxIdempotencyKeyLength = 100;

    private sealed record Command(
        TransactionType Type, Guid? Source, Guid? Destination, decimal Amount, string? Description, string? IdempotencyKey);

    public Task<TransactionOutcome> DepositAsync(DepositRequest request, string? idempotencyKey, CancellationToken ct) =>
        ExecuteAsync(new Command(TransactionType.Deposit, null, request.AccountId, request.Amount, request.Description, NormalizeKey(idempotencyKey)), ct);

    public Task<TransactionOutcome> WithdrawAsync(WithdrawalRequest request, string? idempotencyKey, CancellationToken ct) =>
        ExecuteAsync(new Command(TransactionType.Withdrawal, request.AccountId, null, request.Amount, request.Description, NormalizeKey(idempotencyKey)), ct);

    public Task<TransactionOutcome> TransferAsync(TransferRequest request, string? idempotencyKey, CancellationToken ct) =>
        ExecuteAsync(new Command(TransactionType.Transfer, request.SourceAccountId, request.DestinationAccountId, request.Amount, request.Description, NormalizeKey(idempotencyKey)), ct);

    public async Task<TransactionDto> GetAsync(Guid id, CancellationToken ct)
    {
        var tx = await transactions.GetByIdAsync(id, ct) ?? throw new NotFoundException("Transaction", id);
        return tx.ToDto();
    }

    public async Task<TransactionDto> GetByNumberAsync(string transactionNumber, CancellationToken ct)
    {
        var tx = await transactions.GetByNumberAsync(transactionNumber, ct) ?? throw new NotFoundException("Transaction", transactionNumber);
        return tx.ToDto();
    }

    public async Task<PagedResult<TransactionDto>> GetAccountHistoryAsync(Guid accountId, TransactionHistoryQuery query, CancellationToken ct)
    {
        if (query.From > query.To)
            throw new RequestValidationException(nameof(query.From), "'from' must not be later than 'to'.");
        if (query.MinAmount > query.MaxAmount)
            throw new RequestValidationException(nameof(query.MinAmount), "'minAmount' must not exceed 'maxAmount'.");
        if (!await accounts.ExistsAsync(accountId, ct)) throw new NotFoundException("Account", accountId);

        // Npgsql only accepts UTC offsets for timestamptz.
        var normalized = query with { From = query.From?.ToUniversalTime(), To = query.To?.ToUniversalTime() };
        var page = await transactions.SearchByAccountAsync(accountId, normalized, ct);
        return page.Map(t => t.ToDto(accountId));
    }

    private async Task<TransactionOutcome> ExecuteAsync(Command command, CancellationToken ct)
    {
        Validate(command);

        if (command.IdempotencyKey is not null)
        {
            var existing = await transactions.GetByIdempotencyKeyAsync(command.IdempotencyKey, ct);
            if (existing is not null) return Replay(existing, command);
        }

        try
        {
            var transaction = await uow.ExecuteInTransactionAsync(innerCt => ProcessAsync(command, innerCt), ct);
            return new TransactionOutcome(transaction.ToDto(), IsReplay: false);
        }
        catch (UniqueConstraintViolationException ex) when (ex.ConstraintName == ConstraintNames.TransactionIdempotencyKey)
        {
            // A concurrent request with the same key committed first; return its result.
            var existing = await transactions.GetByIdempotencyKeyAsync(command.IdempotencyKey!, ct);
            if (existing is null) throw;
            return Replay(existing, command);
        }
    }

    private async Task<FinancialTransaction> ProcessAsync(Command command, CancellationToken ct)
    {
        var ids = new[] { command.Source, command.Destination }.OfType<Guid>().ToArray();

        // Lock every involved account row (ordered) before reading balances: no lost updates, no deadlocks.
        var locked = await accounts.LockForUpdateAsync(ids, ct);
        foreach (var id in ids)
            if (!locked.ContainsKey(id)) throw new NotFoundException("Account", id);

        var source = command.Source is { } s ? locked[s] : null;
        var destination = command.Destination is { } d ? locked[d] : null;
        var now = clock.GetUtcNow();

        var transaction = FinancialTransaction.Create(
            command.Type, command.Amount, (source ?? destination)!.Currency,
            command.Source, command.Destination, command.IdempotencyKey, command.Description, now);

        var check = Evaluate(source, destination, command.Amount);
        if (check.IsSuccess)
        {
            source?.Debit(command.Amount, now);
            destination?.Credit(command.Amount, now);
            transaction.MarkSucceeded(now);
        }
        else
        {
            // Business failures are recorded (for audit and statistics) but never move money.
            transaction.MarkFailed(check.Error!, now);
        }

        transactions.Add(transaction);
        await uow.SaveChangesAsync(ct);

        logger.LogInformation("Transaction {TransactionNumber} {Type} {Status} {FailureCode}",
            transaction.TransactionNumber, transaction.Type, transaction.Status, transaction.FailureCode);
        return transaction;
    }

    private static Result Evaluate(Account? source, Account? destination, decimal amount)
    {
        if (source is not null && destination is not null && source.Currency != destination.Currency)
            return Result.Failure(DomainErrors.CurrencyMismatch());

        if (source is not null)
        {
            var debit = source.CanDebit(amount);
            if (debit.IsFailure) return debit;
        }

        if (destination is not null)
        {
            var credit = destination.CanCredit(amount);
            if (credit.IsFailure) return credit;
        }

        return Result.Success;
    }

    private static TransactionOutcome Replay(FinancialTransaction existing, Command command)
    {
        if (!existing.Matches(command.Type, command.Amount, command.Source, command.Destination))
            throw new ConflictException("IDEMPOTENCY_KEY_REUSED", "The Idempotency-Key was already used with a different request.");
        return new TransactionOutcome(existing.ToDto(), IsReplay: true);
    }

    private static string? NormalizeKey(string? key) => string.IsNullOrWhiteSpace(key) ? null : key.Trim();

    private static void Validate(Command command)
    {
        var errors = new Dictionary<string, string[]>();

        var amountError = MoneyRules.Validate(command.Amount);
        if (amountError is not null) errors["amount"] = [amountError];

        if (command.Source == Guid.Empty) errors["sourceAccountId"] = ["Account id is required."];
        if (command.Destination == Guid.Empty)
            errors[command.Type == TransactionType.Deposit ? "accountId" : "destinationAccountId"] = ["Account id is required."];

        if (command.Type == TransactionType.Withdrawal && errors.Remove("sourceAccountId"))
            errors["accountId"] = ["Account id is required."];

        if (command.Type == TransactionType.Transfer && command.Source == command.Destination && command.Source != Guid.Empty)
            errors["destinationAccountId"] = ["Source and destination accounts must differ."];

        if (command.IdempotencyKey is { Length: > MaxIdempotencyKeyLength })
            errors["Idempotency-Key"] = [$"Idempotency-Key must not exceed {MaxIdempotencyKeyLength} characters."];

        if (errors.Count > 0) throw new RequestValidationException(errors);
    }
}
