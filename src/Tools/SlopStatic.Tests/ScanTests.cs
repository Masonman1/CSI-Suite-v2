using SlopStatic;
using Xunit;

namespace SlopStatic.Tests;

public sealed class ScanTests
{
    [Fact]
    public void Duplicate_field_names_across_types_are_hits()
    {
        var hits = SlopStaticScan.Evaluate(
        [
            Surface("One.cs", "class One { private bool _idle; }"),
            Surface("Two.cs", "class Two { private bool _idle; }")
        ]);

        Assert.Equal(2, hits.Count(hit => hit.Section == DuplicateFieldScan.Section));
        Assert.Contains(hits, hit => hit.Member == "One._idle");
        Assert.Contains(hits, hit => hit.Member == "Two._idle");
    }

    [Fact]
    public void Subscribe_with_three_sources_is_a_hit()
    {
        var hits = SlopStaticScan.Evaluate(
        [
            Surface(
                "Owner.cs",
                """
                class Owner
                {
                    private A _a;
                    private B _b;
                    private C _c;
                    internal void Subscribe()
                    {
                        _a.Changed += OnChanged;
                        _b.Changed += OnChanged;
                        _c.Changed += OnChanged;
                    }
                    private void OnChanged() {}
                }
                class A { internal event System.Action? Changed; }
                class B { internal event System.Action? Changed; }
                class C { internal event System.Action? Changed; }
                """)
        ]);

        Assert.Contains(hits, hit => hit.Section == SubscribeFanoutScan.Section && hit.Member == "Owner.Subscribe");
    }

    [Fact]
    public void Forward_then_flag_is_a_hit()
    {
        var hits = SlopStaticScan.Evaluate(
        [
            Surface(
                "Owner.cs",
                """
                class Layout { internal void AttachShown() {} }
                class Owner
                {
                    private readonly Layout _layout = new();
                    private bool _idle;
                    internal void AttachTool()
                    {
                        _idle = false;
                        _layout.AttachShown();
                    }
                }
                """)
        ]);

        Assert.Contains(hits, hit => hit.Section == ForwardFlagScan.Section && hit.Member == "Owner.AttachTool");
    }

    [Fact]
    public void Guard_then_flag_is_not_a_forward_hit()
    {
        var hits = SlopStaticScan.Evaluate(
        [
            Surface(
                "Owner.cs",
                """
                class Owner
                {
                    private string? _afterTools;
                    internal void ReportAfterTools(string message)
                    {
                        System.ArgumentNullException.ThrowIfNull(message);
                        _afterTools = message;
                    }
                }
                """)
        ]);

        Assert.DoesNotContain(hits, hit => hit.Section == ForwardFlagScan.Section);
    }

    [Fact]
    public void Event_with_three_listeners_is_a_hit()
    {
        var hits = SlopStaticScan.Evaluate(
        [
            Surface(
                "Switch.cs",
                """
                class ToolSwitch { internal event System.Action? Switched; }
                """),
            Surface(
                "A.cs",
                """
                class A
                {
                    private ToolSwitch _tools = new();
                    internal void Subscribe() { _tools.Switched += OnSwitched; }
                    private void OnSwitched() {}
                }
                """),
            Surface(
                "B.cs",
                """
                class B
                {
                    private ToolSwitch _tools = new();
                    internal void Subscribe() { _tools.Switched += OnSwitched; }
                    private void OnSwitched() {}
                }
                """),
            Surface(
                "C.cs",
                """
                class C
                {
                    private ToolSwitch _tools = new();
                    internal void Subscribe() { _tools.Switched += OnSwitched; }
                    private void OnSwitched() {}
                }
                """)
        ]);

        Assert.Contains(hits, hit => hit.Section == EventFanoutScan.Section && hit.Member == "ToolSwitch.Switched");
    }

    [Fact]
    public void Live_ToolSwitch_read_outside_handler_is_a_hit()
    {
        var hits = SlopStaticScan.Evaluate(
        [
            Surface(
                "Switch.cs",
                """
                class ToolSwitch
                {
                    internal event System.Action? Switched;
                    internal int Kind => 0;
                }
                """),
            Surface(
                "Owner.cs",
                """
                class Owner
                {
                    private ToolSwitch _tools = new();
                    internal void Subscribe() { _tools.Switched += OnSwitched; }
                    private void OnSwitched() { var kind = _tools.Kind; }
                    internal void Tick() { var kind = _tools.Kind; }
                }
                """)
        ]);

        Assert.Contains(hits, hit => hit.Section == LiveToolSwitchScan.Section && hit.Member == "Owner.Tick");
        Assert.DoesNotContain(hits, hit => hit.Section == LiveToolSwitchScan.Section && hit.Member == "Owner.OnSwitched");
    }

    [Fact]
    public void Subscription_order_comment_is_a_hit()
    {
        var hits = SlopStaticScan.Evaluate(
        [
            Surface("Owner.cs", "class Owner { /* must be subscribed before layout */ }")
        ]);

        Assert.Contains(hits, hit => hit.Section == OrderCommentScan.Section);
    }

    [Fact]
    public void Constructor_with_nine_parameters_is_a_hit()
    {
        var hits = SlopStaticScan.Evaluate(
        [
            Surface(
                "Owner.cs",
                "class Owner { public Owner(int a, int b, int c, int d, int e, int f, int g, int h, int i) {} }")
        ]);

        Assert.Contains(hits, hit => hit.Section == ConstructorArityScan.Section && hit.Member == "Owner.Owner");
    }

    [Fact]
    public void Constructor_with_eight_parameters_is_not_a_hit()
    {
        var hits = SlopStaticScan.Evaluate(
        [
            Surface(
                "Owner.cs",
                "class Owner { public Owner(int a, int b, int c, int d, int e, int f, int g, int h) {} }")
        ]);

        Assert.DoesNotContain(hits, hit => hit.Section == ConstructorArityScan.Section);
    }

    private static SourceFile Surface(string name, string text)
    {
        return new SourceFile("src/Libs/PdfViewer/Surface/" + name, text);
    }
}
