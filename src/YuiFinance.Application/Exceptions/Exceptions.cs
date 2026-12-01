namespace YuiFinance.Application.Exceptions;

public sealed class NotFoundException(string resource, object id)
    : Exception($"{resource} '{id}' was not found.")
{
    public string Resource { get; } = resource;
}

public sealed class RequestValidationException : Exception
{
    public RequestValidationException(IDictionary<string, string[]> errors) : base("One or more validation errors occurred.") =>
        Errors = errors;

    public RequestValidationException(string field, string message)
        : this(new Dictionary<string, string[]> { [field] = [message] }) { }

    public IDictionary<string, string[]> Errors { get; }
}

public sealed class ConflictException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

/// <summary>Raised by the persistence layer when a unique index rejects a write.</summary>
public sealed class UniqueConstraintViolationException(string constraintName, Exception? inner = null)
    : Exception($"Unique constraint '{constraintName}' was violated.", inner)
{
    public string ConstraintName { get; } = constraintName;
}

public static class ConstraintNames
{
    public const string CustomerEmail = "ux_customers_email";
    public const string TransactionIdempotencyKey = "ux_transactions_idempotency_key";
}
