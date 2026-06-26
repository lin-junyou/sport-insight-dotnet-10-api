namespace SportInsight.Core.Common;

public enum ErrorType
{
    None = 0,
    Validation = 1,
    NotFound = 2,
    Conflict = 3,
    Unauthorized = 4,
    Forbidden = 5,
}

public class Result
{
    public bool Succeeded { get; }
    public ErrorType ErrorType { get; }
    public string? Error { get; }

    protected Result(bool succeeded, ErrorType errorType, string? error)
    {
        Succeeded = succeeded;
        ErrorType = errorType;
        Error = error;
    }

    public static Result Success() => new(true, ErrorType.None, null);

    public static Result Failure(ErrorType type, string error) => new(false, type, error);

    public static Result NotFound(string error = "Resource not found.") =>
        Failure(ErrorType.NotFound, error);

    public static Result Conflict(string error) => Failure(ErrorType.Conflict, error);

    public static Result Validation(string error) => Failure(ErrorType.Validation, error);

    public static Result Forbidden(string error = "Forbidden.") =>
        Failure(ErrorType.Forbidden, error);
}

public class Result<T> : Result
{
    public T? Value { get; }

    private Result(bool succeeded, T? value, ErrorType errorType, string? error)
        : base(succeeded, errorType, error)
    {
        Value = value;
    }

    public static Result<T> Success(T value) => new(true, value, ErrorType.None, null);

    public static new Result<T> Failure(ErrorType type, string error) =>
        new(false, default, type, error);

    public static new Result<T> NotFound(string error = "Resource not found.") =>
        Failure(ErrorType.NotFound, error);

    public static new Result<T> Conflict(string error) => Failure(ErrorType.Conflict, error);

    public static new Result<T> Validation(string error) => Failure(ErrorType.Validation, error);

    public static new Result<T> Forbidden(string error = "Forbidden.") =>
        Failure(ErrorType.Forbidden, error);
}
