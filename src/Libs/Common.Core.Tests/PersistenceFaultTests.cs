using System.Text.Json;
using Common.Core;
using Xunit;

namespace Common.Core.Tests;

public sealed class PersistenceFaultTests
{
    [Fact]
    public void Is_matches_io_access_and_json_failures()
    {
        Assert.True(PersistenceFault.Is(new IOException("disk")));
        Assert.True(PersistenceFault.Is(new UnauthorizedAccessException("denied")));
        Assert.True(PersistenceFault.Is(new JsonException("json")));
    }

    [Fact]
    public void Is_rejects_other_exceptions_and_null()
    {
        Assert.False(PersistenceFault.Is(new InvalidOperationException("no")));
        Assert.False(PersistenceFault.Is(new InvalidDataException("data")));
        Assert.Throws<ArgumentNullException>(() => PersistenceFault.Is(null!));
    }
}
