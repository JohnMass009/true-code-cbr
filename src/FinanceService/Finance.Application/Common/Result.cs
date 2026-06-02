namespace Finance.Application.Common;

// Own minimal Result contract, duplicated per service on purpose (no Shared
// project — see specs/01). Identical copy to User.Application.Common.Result.
public record Error(string Code, string Message);

public class Result
{
    public bool IsSuccess { get; protected init; }
    public bool IsFailure => !IsSuccess;
    public Error? Error { get; protected init; }

    public static Result Success() => new() { IsSuccess = true };
    public static Result Failure(Error error) => new() { IsSuccess = false, Error = error };
    public static Result<T> Success<T>(T value) => Result<T>.Success(value);
    public static Result<T> Failure<T>(Error error) => Result<T>.Failure(error);
}

public sealed class Result<T> : Result
{
    public T? Value { get; private init; }

    public static Result<T> Success(T value) => new() { IsSuccess = true, Value = value };
    public static new Result<T> Failure(Error error) => new() { IsSuccess = false, Error = error };
}
