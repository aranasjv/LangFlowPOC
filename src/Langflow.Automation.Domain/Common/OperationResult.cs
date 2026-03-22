namespace Langflow.Automation.Domain.Common;

public sealed record OperationResult<T>(
    bool Success,
    string Message,
    T? Value)
{
    public static OperationResult<T> Ok(string message, T value) => new(true, message, value);

    public static OperationResult<T> Fail(string message) => new(false, message, default);
}
