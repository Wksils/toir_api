
namespace toir_api.Common;

public record ApiResponse<T>(
    bool Success,
    T? Data,
    string Message,
    string? ErrorCode = null);