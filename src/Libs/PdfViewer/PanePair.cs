namespace PdfViewer;

internal sealed class PanePair<T>
    where T : class
{
    private readonly PagePane _secondary;

    public PanePair(PagePane secondary, T primary, T secondaryItem)
    {
        ArgumentNullException.ThrowIfNull(secondary);
        ArgumentNullException.ThrowIfNull(primary);
        ArgumentNullException.ThrowIfNull(secondaryItem);
        _secondary = secondary;
        Primary = primary;
        Secondary = secondaryItem;
    }

    public T Primary { get; }

    public T Secondary { get; }

    public T For(PagePane pane)
    {
        return ReferenceEquals(pane, _secondary) ? Secondary : Primary;
    }
}
