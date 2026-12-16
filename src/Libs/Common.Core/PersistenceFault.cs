using System.Text.Json;

namespace Common.Core;

public sealed class PersistenceFault : EventArgs
{
    public PersistenceFault(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        Exception = exception;
    }

    public Exception Exception { get; }

    public static bool Is(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return exception is IOException
            or UnauthorizedAccessException
            or JsonException;
    }
}
