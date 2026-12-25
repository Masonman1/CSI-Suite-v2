using System.IO;
using Common.Core;
using Xunit;

namespace PdfViewer.Tests;

public sealed class ToolSwitchTests
{
    [Fact]
    public async Task Switch_raises_idle_then_switched_and_owns_the_active_tool()
    {
        var path = NewPath();
        try
        {
            var tools = new ToolSwitch(new UIPersistence(path), _ => { });
            var order = new List<string>();
            tools.ExitedToIdle += () =>
            {
                order.Add("idle");
                tools.Release();
            };
            tools.Switched += () => order.Add("switched");

            Assert.True(await tools.SwitchAsync(SurfaceToolKind.Rectangle, Task.CompletedTask));
            Assert.Equal(["idle", "switched"], order);
            Assert.Equal(SurfaceToolKind.Rectangle, tools.Kind);
            Assert.NotNull(tools.Active);
            Assert.Equal(SurfaceToolKind.Rectangle, tools.Active.Kind);

            tools.Release();
            Assert.Null(tools.Active);
            Assert.Equal(SurfaceToolKind.Rectangle, tools.Kind);
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public async Task Switch_waits_for_the_persisting_task()
    {
        var path = NewPath();
        try
        {
            var tools = new ToolSwitch(new UIPersistence(path), _ => { });
            var switched = 0;
            tools.Switched += () => switched++;
            var persisting = new TaskCompletionSource();
            var run = tools.SwitchAsync(SurfaceToolKind.Select, persisting.Task);

            Assert.False(run.IsCompleted);
            Assert.Equal(0, switched);
            Assert.Null(tools.Active);

            persisting.SetResult();
            Assert.True(await run);
            Assert.Equal(1, switched);
            Assert.Equal(SurfaceToolKind.Select, tools.Kind);
            Assert.NotNull(tools.Active);
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public async Task Switch_reports_a_persistence_fault_and_does_not_raise_switched()
    {
        var path = NewPath();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, "{");
            string? fault = null;
            var tools = new ToolSwitch(new UIPersistence(path), message => fault = message);
            var idle = 0;
            var switched = 0;
            tools.ExitedToIdle += () =>
            {
                idle++;
                tools.Release();
            };
            tools.Switched += () => switched++;

            Assert.False(await tools.SwitchAsync(SurfaceToolKind.Rectangle, Task.CompletedTask));
            Assert.Equal(1, idle);
            Assert.Equal(0, switched);
            Assert.False(string.IsNullOrEmpty(fault));
            Assert.Null(tools.Active);
            Assert.Equal(SurfaceToolKind.Select, tools.Kind);
        }
        finally
        {
            Delete(path);
        }
    }

    private static string NewPath() =>
        Path.Combine(Path.GetTempPath(), "csi-tool-switch-" + Guid.NewGuid().ToString("N"), "ui.json");

    private static void Delete(string path)
    {
        var directory = Path.GetDirectoryName(path);
        if (directory is not null && Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
