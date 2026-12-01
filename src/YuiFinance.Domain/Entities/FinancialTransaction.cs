using System.Security.Cryptography;
using YuiFinance.Domain.Common;
using YuiFinance.Domain.Enums;

namespace YuiFinance.Domain.Entities;

/// <summary>
/// Immutable financial record. Once finalized (Succeeded/Failed) it is never changed or deleted;
/// the database enforces this with a trigger.
/// </summary>
public sealed class FinancialTransaction
{
    private FinancialTransaction() { } // EF Core

    public Guid Id { get; private set; }
    public string TransactionNumber { get; private set; } = null!;
    public TransactionType Type { get; private set; }
    public TransactionStatus Status { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = null!;
    public Guid? SourceAccountId { get; private set; }
    public Guid? DestinationAccountId { get; private set; }
    public string? IdempotencyKey { get; private set; }
    public string? Description { get; private set; }
    public string? FailureCode { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public static FinancialTransaction Create(
        TransactionType type, decimal amount, string currency,
        Guid? sourceAccountId, Guid? destinationAccountId,
        string? idempotencyKey, string? description, DateTimeOffset now) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            TransactionNumber = GenerateNumber(now),
            Type = type,
            Status = TransactionStatus.Pending,
            Amount = amount,
            Currency = currency,
            SourceAccountId = sourceAccountId,
            DestinationAccountId = destinationAccountId,
            IdempotencyKey = idempotencyKey,
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            CreatedAt = now
        };

    public void MarkSucceeded(DateTimeOffset now)
    {
        EnsurePending();
        Status = TransactionStatus.Succeeded;
        CompletedAt = now;
    }

    public void MarkFailed(Error error, DateTimeOffset now)
    {
        EnsurePending();
        Status = TransactionStatus.Failed;
        FailureCode = error.Code;
        FailureReason = error.Message;
        CompletedAt = now;
    }

    /// <summary>Used to detect an Idempotency-Key being reused for a different request.</summary>
    public bool Matches(TransactionType type, decimal amount, Guid? source, Guid? destination) =>
        Type == type && Amount == amount && SourceAccountId == source && DestinationAccountId == destination;

    private void EnsurePending()
    {
        if (Status != TransactionStatus.Pending)
            throw new InvalidOperationException($"Transaction {TransactionNumber} is already {Status}.");
    }

    private static string GenerateNumber(DateTimeOffset now) =>
        $"TRX-{now:yyyyMMdd}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(5))}";
}
