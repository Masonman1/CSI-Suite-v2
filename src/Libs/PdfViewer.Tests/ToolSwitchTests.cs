using System.IO;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class ToolSwitchTests
{
    [Fact]
    public void Switch_from_idle_raises_switched_and_owns_the_active_tool()
    {
        var path = NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                using var layout = NewLayout(path);
                var tools = new ToolSwitch(new UIPersistence(path), _ => { }, layout);
                var order = new List<string>();
                ToolSwitchSnapshot? idle = null;
                ToolSwitchSnapshot? switched = null;
                tools.ExitedToIdle += snapshot =>
                {
                    idle = snapshot;
                    order.Add("idle");
                };
                tools.Switched += snapshot =>
                {
                    switched = snapshot;
                    order.Add("switched");
                    Assert.Equal(SurfaceToolKind.Rectangle, snapshot.Kind);
                    Assert.NotNull(snapshot.Active);
                    Assert.Equal(SurfaceToolKind.Rectangle, snapshot.Active.Kind);
                    Assert.False(snapshot.Idle);
                    Assert.Same(tools.Active, snapshot.Active);
                    Assert.Same(tools.Switching, snapshot.Switching);
                };

                Assert.True(ViewerTestHost.Await(tools.SwitchAsync(SurfaceToolKind.Rectangle, Task.CompletedTask)));
                Assert.Equal(["switched"], order);
                Assert.Null(idle);
                Assert.NotNull(switched);
                Assert.Equal(SurfaceToolKind.Rectangle, tools.Kind);
                Assert.NotNull(tools.Active);
                Assert.Equal(SurfaceToolKind.Rectangle, tools.Active.Kind);
                Assert.False(tools.Idle);
            });
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public void Switch_waits_for_the_persisting_task()
    {
        var path = NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                using var layout = NewLayout(path);
                var tools = new ToolSwitch(new UIPersistence(path), _ => { }, layout);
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
                Assert.True(ViewerTestHost.Await(run));
                Assert.Equal(1, switched);
                Assert.Equal(SurfaceToolKind.Select, tools.Kind);
                Assert.NotNull(tools.Active);
            });
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public void Switch_to_select_text_and_zoom_raises_idle_then_switched()
    {
        var path = NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                using var layout = NewLayout(path);
                var store = new UIPersistence(path);
                var tools = new ToolSwitch(store, _ => { }, layout);
                var order = new List<string>();
                tools.ExitedToIdle += snapshot =>
                {
                    order.Add("idle");
                    Assert.Same(tools.Switching, snapshot.Switching);
                    Assert.Null(snapshot.Active);
                    Assert.True(snapshot.Idle);
                };
                tools.Switched += snapshot =>
                {
                    order.Add("switched");
                    Assert.Equal(tools.Kind, snapshot.Kind);
                    Assert.Same(tools.Active, snapshot.Active);
                    Assert.Same(tools.Switching, snapshot.Switching);
                    Assert.False(snapshot.Idle);
                };

                Assert.True(ViewerTestHost.Await(tools.SwitchAsync(SurfaceToolKind.SelectText, Task.CompletedTask)));
                Assert.Equal(["switched"], order);
                Assert.Equal(SurfaceToolKind.SelectText, tools.Kind);
                Assert.NotNull(tools.Active);
                Assert.Equal(SurfaceToolKind.SelectText, tools.Active.Kind);
                Assert.False(tools.Active.ShowsStroke);
                Assert.Equal(string.Empty, ViewerTestHost.Await(store.LoadAsync(SurfaceDefaults.ColorKey(SurfaceToolKind.SelectText))));

                order.Clear();
                Assert.True(ViewerTestHost.Await(tools.SwitchAsync(SurfaceToolKind.Zoom, Task.CompletedTask)));
                Assert.Equal(["idle", "switched"], order);
                Assert.Equal(SurfaceToolKind.Zoom, tools.Kind);
                Assert.NotNull(tools.Active);
                Assert.Equal(SurfaceToolKind.Zoom, tools.Active.Kind);
                Assert.False(tools.Active.ShowsStroke);
                Assert.Equal(string.Empty, ViewerTestHost.Await(store.LoadAsync(SurfaceDefaults.ColorKey(SurfaceToolKind.Zoom))));
            });
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public void Switch_reports_a_persistence_fault_and_does_not_raise_switched()
    {
        var path = NewPath();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "{");
            ViewerTestHost.Run(() =>
            {
                using var layout = NewLayout(path);
                string? fault = null;
                var tools = new ToolSwitch(new UIPersistence(path), message => fault = message, layout);
                var idle = 0;
                var switched = 0;
                tools.ExitedToIdle += snapshot =>
                {
                    idle++;
                    Assert.Equal(SurfaceToolKind.Select, snapshot.Kind);
                    Assert.Null(snapshot.Active);
                    Assert.True(snapshot.Idle);
                    Assert.Same(tools.Switching, snapshot.Switching);
                };
                tools.Switched += _ => switched++;

                Assert.False(ViewerTestHost.Await(tools.SwitchAsync(SurfaceToolKind.Rectangle, Task.CompletedTask)));
                Assert.Equal(0, idle);
                Assert.Equal(0, switched);
                Assert.False(string.IsNullOrEmpty(fault));
                Assert.Null(tools.Active);
                Assert.Equal(SurfaceToolKind.Select, tools.Kind);
                Assert.True(tools.Idle);
            });
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public void ExitToIdle_raises_idle_without_switching()
    {
        var path = NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                using var layout = NewLayout(path);
                var tools = new ToolSwitch(new UIPersistence(path), _ => { }, layout);
                Assert.True(ViewerTestHost.Await(tools.SwitchAsync(SurfaceToolKind.Rectangle, Task.CompletedTask)));
                ToolSwitchSnapshot? idle = null;
                var switched = 0;
                tools.ExitedToIdle += snapshot =>
                {
                    idle = snapshot;
                    Assert.Null(tools.Active);
                    Assert.True(tools.Idle);
                };
                tools.Switched += _ => switched++;

                tools.ExitToIdle();
                Assert.NotNull(idle);
                Assert.Equal(SurfaceToolKind.Select, idle.Kind);
                Assert.Equal(SurfaceToolKind.Select, idle.Base);
                Assert.Null(idle.Active);
                Assert.True(idle.Idle);
                Assert.Equal(0, switched);
                Assert.Null(tools.Active);
                Assert.Equal(SurfaceToolKind.Select, tools.Kind);
                Assert.Equal(SurfaceToolKind.Select, tools.Base);
                Assert.True(tools.Idle);
            });
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public void ExitToIdle_returns_immediately_when_already_idle_and_nothing_is_selected_or_edited()
    {
        var path = NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                using var layout = NewLayout(path);
                var tools = new ToolSwitch(new UIPersistence(path), _ => { }, layout);
                var idle = 0;
                var switched = 0;
                tools.ExitedToIdle += _ => idle++;
                tools.Switched += _ => switched++;

                Assert.True(tools.Idle);
                Assert.Null(tools.Active);
                tools.ExitToIdle();
                Assert.Equal(0, idle);
                Assert.Equal(0, switched);
                Assert.True(tools.Idle);
                Assert.Null(tools.Active);
                Assert.Equal(SurfaceToolKind.Select, tools.Kind);

                Assert.True(ViewerTestHost.Await(tools.SwitchAsync(SurfaceToolKind.Rectangle, Task.CompletedTask)));
                Assert.Equal(1, switched);
                tools.ExitToIdle();
                Assert.Equal(1, idle);
                Assert.True(tools.Idle);

                tools.ExitToIdle();
                Assert.Equal(1, idle);
                Assert.Equal(1, switched);
                Assert.True(tools.Idle);
                Assert.Null(tools.Active);
                Assert.Equal(SurfaceToolKind.Select, tools.Kind);
                Assert.Equal(SurfaceToolKind.Select, tools.Base);
            });
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public void Property_change_raises_applied_after_the_active_tool_holds_the_new_value()
    {
        var path = NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                using var layout = NewLayout(path);
                var tools = new ToolSwitch(new UIPersistence(path), _ => { }, layout);
                Assert.True(ViewerTestHost.Await(tools.SwitchAsync(SurfaceToolKind.Rectangle, Task.CompletedTask)));
                Assert.NotNull(tools.Active);
                ViewerTestHost.Await(tools.Active.SetStrokeAsync(Colors.Blue, 6));
                ToolSwitchSnapshot? applied = null;
                var switched = 0;
                var idle = 0;
                tools.Applied += snapshot =>
                {
                    applied = snapshot;
                    Assert.Equal(SurfaceToolKind.Rectangle, snapshot.Kind);
                    Assert.NotNull(snapshot.Active);
                    Assert.Same(tools.Active, snapshot.Active);
                    Assert.Equal(Colors.Blue, snapshot.Active.Color);
                    Assert.Equal(6, snapshot.Active.Thickness);
                    Assert.False(snapshot.Idle);
                    Assert.Same(tools.Switching, snapshot.Switching);
                };
                tools.Switched += _ => switched++;
                tools.ExitedToIdle += _ => idle++;

                tools.CompletePropertyChange();
                Assert.NotNull(applied);
                Assert.Equal(0, switched);
                Assert.Equal(0, idle);
                Assert.Equal(Colors.Blue, tools.Active.Color);
                Assert.Equal(6, tools.Active.Thickness);
                Assert.False(tools.Idle);
            });
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public void Switch_returns_immediately_when_the_requested_kind_is_already_active()
    {
        var path = NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                using var layout = NewLayout(path);
                var store = new UIPersistence(path);
                var tools = new ToolSwitch(store, _ => { }, layout);
                Assert.True(ViewerTestHost.Await(tools.SwitchAsync(SurfaceToolKind.Rectangle, Task.CompletedTask)));
                Assert.NotNull(tools.Active);
                ViewerTestHost.Await(tools.Active.SetStrokeAsync(Colors.Blue, 6));
                var active = tools.Active;
                var switching = tools.Switching;
                var idle = 0;
                var switched = 0;
                tools.ExitedToIdle += _ => idle++;
                tools.Switched += _ => switched++;
                ViewerTestHost.Await(store.SaveAsync(SurfaceDefaults.ThicknessKey(SurfaceToolKind.Rectangle), "11"));

                var persisting = new TaskCompletionSource();
                var run = tools.SwitchAsync(SurfaceToolKind.Rectangle, persisting.Task);
                Assert.True(run.IsCompleted);
                Assert.True(ViewerTestHost.Await(run));
                Assert.Equal(0, idle);
                Assert.Equal(0, switched);
                Assert.Same(active, tools.Active);
                Assert.Same(switching, tools.Switching);
                Assert.Equal(SurfaceToolKind.Rectangle, tools.Kind);
                Assert.Equal(Colors.Blue, tools.Active.Color);
                Assert.Equal(6, tools.Active.Thickness);
                Assert.False(tools.Idle);

                persisting.SetResult();
                Assert.True(ViewerTestHost.Await(tools.SwitchAsync(SurfaceToolKind.Highlight, Task.CompletedTask)));
                Assert.Equal(1, idle);
                Assert.Equal(1, switched);
                Assert.Equal(SurfaceToolKind.Highlight, tools.Kind);
                Assert.NotNull(tools.Active);
                Assert.Equal(SurfaceToolKind.Highlight, tools.Active.Kind);
            });
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public void Switch_still_runs_when_the_kind_matches_but_the_tool_is_idle()
    {
        var path = NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                using var layout = NewLayout(path);
                var tools = new ToolSwitch(new UIPersistence(path), _ => { }, layout);
                var idle = 0;
                var switched = 0;
                tools.ExitedToIdle += _ => idle++;
                tools.Switched += _ => switched++;

                Assert.True(tools.Idle);
                Assert.Equal(SurfaceToolKind.Select, tools.Kind);
                Assert.True(ViewerTestHost.Await(tools.SwitchAsync(SurfaceToolKind.Select, Task.CompletedTask)));
                Assert.Equal(0, idle);
                Assert.Equal(1, switched);
                Assert.False(tools.Idle);
                Assert.Equal(SurfaceToolKind.Select, tools.Kind);

                tools.ExitToIdle();
                Assert.Equal(1, idle);
                Assert.True(tools.Idle);
                Assert.Equal(SurfaceToolKind.Select, tools.Kind);

                Assert.True(ViewerTestHost.Await(tools.SwitchAsync(SurfaceToolKind.Select, Task.CompletedTask)));
                Assert.Equal(1, idle);
                Assert.Equal(2, switched);
                Assert.False(tools.Idle);
                Assert.NotNull(tools.Active);
                Assert.Equal(SurfaceToolKind.Select, tools.Active.Kind);
            });
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public void Switch_waits_when_the_same_kind_is_requested_while_a_switch_is_in_progress()
    {
        var path = NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                using var layout = NewLayout(path);
                var tools = new ToolSwitch(new UIPersistence(path), _ => { }, layout);
                var idle = 0;
                var switched = 0;
                tools.ExitedToIdle += _ => idle++;
                tools.Switched += _ => switched++;
                var persisting = new TaskCompletionSource();
                var first = tools.SwitchAsync(SurfaceToolKind.Rectangle, persisting.Task);
                var second = tools.SwitchAsync(SurfaceToolKind.Rectangle, Task.CompletedTask);

                Assert.False(first.IsCompleted);
                Assert.False(second.IsCompleted);
                Assert.Equal(0, switched);
                Assert.Null(tools.Active);

                persisting.SetResult();
                Assert.True(ViewerTestHost.Await(first));
                Assert.True(ViewerTestHost.Await(second));
                Assert.Equal(0, idle);
                Assert.Equal(1, switched);
                Assert.Equal(SurfaceToolKind.Rectangle, tools.Kind);
                Assert.NotNull(tools.Active);
                Assert.False(tools.Idle);
            });
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public void Idle_snapshot_is_already_released_when_listeners_run()
    {
        var path = NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                using var layout = NewLayout(path);
                var tools = new ToolSwitch(new UIPersistence(path), _ => { }, layout);
                Assert.True(ViewerTestHost.Await(tools.SwitchAsync(SurfaceToolKind.Rectangle, Task.CompletedTask)));
                ToolSwitchSnapshot? idle = null;
                tools.ExitedToIdle += snapshot => idle = snapshot;

                Assert.True(ViewerTestHost.Await(tools.SwitchAsync(SurfaceToolKind.Highlight, Task.CompletedTask)));
                Assert.NotNull(idle);
                Assert.Equal(SurfaceToolKind.Select, idle.Kind);
                Assert.Equal(SurfaceToolKind.Select, idle.Base);
                Assert.Null(idle.Active);
                Assert.True(idle.Idle);
                Assert.Equal(SurfaceToolKind.Highlight, tools.Kind);
                Assert.Equal(SurfaceToolKind.Select, tools.Base);
                Assert.NotNull(tools.Active);
                Assert.Equal(SurfaceToolKind.Highlight, tools.Active.Kind);
            });
        }
        finally
        {
            Delete(path);
        }
    }

    private static DocumentPaneLayout NewLayout(string path)
    {
        return new DocumentPaneLayout(
            new Grid(),
            new Grid(),
            new SurfacePageView(),
            new UIPersistence(path),
            new DocumentSessions(),
            0.5,
            4,
            Brushes.Black,
            _ => { });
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
