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

    public MarkupToolState(ICommand stop)
    {
        ArgumentNullException.ThrowIfNull(stop);
        Stop = stop;
    }

    public bool IsActive => (bool)GetValue(IsActiveProperty);

    public string Name => (string)GetValue(NameProperty);

    public ICommand Stop { get; }

    internal void Publish(MarkupToolKind kind)
    {
        SetValue(NameProperty, MarkupTools.Name(kind));
        SetValue(IsActiveProperty, kind != MarkupToolKind.None);
    }
}
