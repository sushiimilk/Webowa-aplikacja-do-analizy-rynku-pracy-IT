namespace RynekIT.Application.Abstractions;

public sealed class UnreadableCvFileException(string message, Exception? innerException = null)
    : Exception(message, innerException);
