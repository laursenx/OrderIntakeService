namespace OrderIntakeService.Models.Domain;

/// <summary>
/// Result returned from the service layer to the controller after an operation attempt.
/// </summary>
public class ServiceResult
{
    public bool Success { get; private set; }
    public bool IsNotFound { get; private set; }
    public string? ErrorMessage { get; private set; }

    private ServiceResult() { }

    public static ServiceResult Ok() => new ServiceResult { Success = true };

    public static ServiceResult Fail(string errorMessage) =>
        new ServiceResult { Success = false, ErrorMessage = errorMessage };

    public static ServiceResult NotFound(string errorMessage) =>
        new ServiceResult
        {
            Success = false,
            IsNotFound = true,
            ErrorMessage = errorMessage,
        };
}

/// <summary>
/// Result with a typed payload for operations that return data.
/// </summary>
public class ServiceResult<T>
{
    public bool Success { get; private set; }
    public bool IsNotFound { get; private set; }
    public string? ErrorMessage { get; private set; }
    public T? Data { get; private set; }

    private ServiceResult() { }

    public static ServiceResult<T> Ok(T data) =>
        new ServiceResult<T> { Success = true, Data = data };

    public static ServiceResult<T> Fail(string errorMessage) =>
        new ServiceResult<T> { Success = false, ErrorMessage = errorMessage };

    public static ServiceResult<T> NotFound(string errorMessage) =>
        new ServiceResult<T>
        {
            Success = false,
            IsNotFound = true,
            ErrorMessage = errorMessage,
        };
}
