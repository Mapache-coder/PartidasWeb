namespace PartidasWeb.Services;

public enum PersistenceFailure
{
    None,
    Validation,
    Duplicate,
    Concurrency,
    NotFound,
    InvalidTransition
}

public sealed record PersistenceResult<T>(
    bool Succeeded,
    T? Value,
    PersistenceFailure Failure,
    string? ErrorCode = null,
    IReadOnlyCollection<string>? Warnings = null)
{
    public static PersistenceResult<T> Success(T value, IReadOnlyCollection<string>? warnings = null) =>
        new(true, value, PersistenceFailure.None, null, warnings);

    public static PersistenceResult<T> Fail(PersistenceFailure failure, string errorCode) =>
        new(false, default, failure, errorCode);
}
