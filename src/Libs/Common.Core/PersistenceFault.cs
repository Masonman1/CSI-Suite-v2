using System.Text.Json;
using System.Diagnostics.CodeAnalysis;

namespace Common.Core;

[SuppressMessage("NDepend", "ND1207:NonStaticClassesShouldBeInstantiatedOrTurnedToStatic", Justification = "Callers use the static Is helper; the type is not constructed.")]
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
