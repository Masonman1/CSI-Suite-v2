using System.IO;
using Common.Core;
using PdfViewer;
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
            ToolSwitchSnapshot? idle = null;
            ToolSwitchSnapshot? switched = null;
            tools.ExitedToIdle += snapshot =>
            {
                idle = snapshot;
                order.Add("idle");
                Assert.Equal(SurfaceToolKind.Select, snapshot.Kind);
                Assert.Null(snapshot.Active);
                Assert.Same(tools.Switching, snapshot.Switching);
                tools.Release();
            };
            tools.Switched += snapshot =>
            {
                switched = snapshot;
                order.Add("switched");
                Assert.Equal(SurfaceToolKind.Rectangle, snapshot.Kind);
                Assert.NotNull(snapshot.Active);
                Assert.Equal(SurfaceToolKind.Rectangle, snapshot.Active.Kind);
                Assert.Same(tools.Active, snapshot.Active);
                Assert.Same(tools.Switching, snapshot.Switching);
            };

            Assert.True(await tools.SwitchAsync(SurfaceToolKind.Rectangle, Task.CompletedTask));
            Assert.Equal(["idle", "switched"], order);
            Assert.NotNull(idle);
            Assert.NotNull(switched);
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
            tools.Switched += snapshot =>
            {
                switched++;
                Assert.Equal(SurfaceToolKind.Select, snapshot.Kind);
                Assert.NotNull(snapshot.Active);
                Assert.Same(tools.Switching, snapshot.Switching);
            };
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
    public async Task Switch_to_select_text_and_zoom_raises_idle_then_switched()
    {
        var path = NewPath();
        try
        {
            var store = new UIPersistence(path);
            var tools = new ToolSwitch(store, _ => { });
            var order = new List<string>();
            tools.ExitedToIdle += snapshot =>
            {
                order.Add("idle");
                Assert.Same(tools.Switching, snapshot.Switching);
                tools.Release();
            };
            tools.Switched += snapshot =>
            {
                order.Add("switched");
                Assert.Equal(tools.Kind, snapshot.Kind);
                Assert.Same(tools.Active, snapshot.Active);
                Assert.Same(tools.Switching, snapshot.Switching);
            };

            Assert.True(await tools.SwitchAsync(SurfaceToolKind.SelectText, Task.CompletedTask));
            Assert.Equal(["idle", "switched"], order);
            Assert.Equal(SurfaceToolKind.SelectText, tools.Kind);
            Assert.NotNull(tools.Active);
            Assert.Equal(SurfaceToolKind.SelectText, tools.Active.Kind);
            Assert.False(tools.Active.ShowsStroke);
            Assert.Equal(string.Empty, await store.LoadAsync(SurfaceDefaults.ColorKey(SurfaceToolKind.SelectText)));

            order.Clear();
            Assert.True(await tools.SwitchAsync(SurfaceToolKind.Zoom, Task.CompletedTask));
            Assert.Equal(["idle", "switched"], order);
            Assert.Equal(SurfaceToolKind.Zoom, tools.Kind);
            Assert.NotNull(tools.Active);
            Assert.Equal(SurfaceToolKind.Zoom, tools.Active.Kind);
            Assert.False(tools.Active.ShowsStroke);
            Assert.Equal(string.Empty, await store.LoadAsync(SurfaceDefaults.ColorKey(SurfaceToolKind.Zoom)));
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
            tools.ExitedToIdle += snapshot =>
            {
                idle++;
                Assert.Equal(SurfaceToolKind.Select, snapshot.Kind);
                Assert.Null(snapshot.Active);
                Assert.Same(tools.Switching, snapshot.Switching);
                tools.Release();
            };
            tools.Switched += _ => switched++;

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

    [Fact]
    public async Task ExitToIdle_raises_idle_without_switching()
    {
        var path = NewPath();
        try
        {
            var tools = new ToolSwitch(new UIPersistence(path), _ => { });
            Assert.True(await tools.SwitchAsync(SurfaceToolKind.Rectangle, Task.CompletedTask));
            var leaving = tools.Active;
            ToolSwitchSnapshot? idle = null;
            var switched = 0;
            tools.ExitedToIdle += snapshot =>
            {
                idle = snapshot;
                tools.Release();
            };
            tools.Switched += _ => switched++;

            tools.ExitToIdle();
            Assert.NotNull(idle);
            Assert.Equal(SurfaceToolKind.Rectangle, idle.Kind);
            Assert.Same(leaving, idle.Active);
            Assert.Equal(0, switched);
            Assert.Null(tools.Active);
            Assert.Equal(SurfaceToolKind.Rectangle, tools.Kind);
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public async Task Idle_snapshot_keeps_the_tool_that_is_leaving()
    {
        var path = NewPath();
        try
        {
            var tools = new ToolSwitch(new UIPersistence(path), _ => { });
            Assert.True(await tools.SwitchAsync(SurfaceToolKind.Rectangle, Task.CompletedTask));
            var leaving = tools.Active;
            ToolSwitchSnapshot? idle = null;
            tools.ExitedToIdle += snapshot =>
            {
                idle = snapshot;
                tools.Release();
            };

            Assert.True(await tools.SwitchAsync(SurfaceToolKind.Highlight, Task.CompletedTask));
            Assert.NotNull(idle);
            Assert.Equal(SurfaceToolKind.Rectangle, idle.Kind);
            Assert.Same(leaving, idle.Active);
            Assert.Equal(SurfaceToolKind.Highlight, tools.Kind);
            Assert.NotNull(tools.Active);
            Assert.Equal(SurfaceToolKind.Highlight, tools.Active.Kind);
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
