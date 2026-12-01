namespace YuiFinance.Domain.Common;

/// <summary>A business-rule violation. Expected outcomes use Result instead of exceptions.</summary>
public sealed record Error(string Code, string Message);

public sealed class Result
{
    public static readonly Result Success = new(null);

    private Result(Error? error) => Error = error;

    public Error? Error { get; }
    public bool IsSuccess => Error is null;
    public bool IsFailure => !IsSuccess;

    public static Result Failure(Error error) => new(error);
}
