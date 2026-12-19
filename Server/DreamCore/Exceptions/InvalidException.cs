namespace DreamCore.Exceptions;

/// <summary>
/// Lỗi nghiệp vụ: message sẽ được trả thẳng về client trong Result.Message.
/// </summary>
public class InvalidException(string? message) : Exception(message);
