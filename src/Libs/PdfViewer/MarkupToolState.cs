using System.Windows;
using System.Windows.Input;

namespace PdfViewer;

public sealed class MarkupToolState : DependencyObject
{
    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(
        nameof(IsActive),
        typeof(bool),
        typeof(MarkupToolState),
        new PropertyMetadata(false));

    public static readonly DependencyProperty NameProperty = DependencyProperty.Register(
        nameof(Name),
        typeof(string),
        typeof(MarkupToolState),
        new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
        nameof(IsExpanded),
        typeof(bool),
        typeof(MarkupToolState),
        new PropertyMetadata(false));

    public MarkupToolState(ICommand stop)
    {
        ArgumentNullException.ThrowIfNull(stop);
        Stop = stop;
    }

    public bool IsActive => (bool)GetValue(IsActiveProperty);

    public string Name => (string)GetValue(NameProperty);

    public bool IsExpanded => (bool)GetValue(IsExpandedProperty);

    public ICommand Stop { get; }

    internal void Publish(MarkupToolKind kind, bool hasSelection)
    {
        var active = kind != MarkupToolKind.None;
        SetValue(NameProperty, MarkupTools.Name(kind));
        SetValue(IsActiveProperty, active);
        SetValue(IsExpandedProperty, active || hasSelection);
    }
}
