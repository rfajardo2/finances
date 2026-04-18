namespace Finances.Application.Abstractions;

public sealed class ApiResponse<T>
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public T? Data { get; init; }

    public static ApiResponse<T> Ok(T? data, string message = "") => new() { Success = true, Message = message, Data = data };
    public static ApiResponse<T> Fail(string message) => new() { Success = false, Message = message };
}

public sealed class CurrentUserContext
{
    public Guid UserId { get; init; }
    public string Email { get; init; } = string.Empty;
    public IReadOnlyCollection<string> Roles { get; init; } = Array.Empty<string>();
}
