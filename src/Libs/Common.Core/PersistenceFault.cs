using System.Text.Json;

namespace Common.Core;

public static class PersistenceFault
{
    public static bool Is(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return exception is IOException
            or UnauthorizedAccessException
            or JsonException;
    }
}
