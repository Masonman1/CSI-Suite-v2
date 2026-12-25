namespace PdfViewer;

internal sealed class SinglePageRenderEventArgs : EventArgs
{
    public CancellationToken Token { get; set; }

    public TaskCompletionSource? Signal { get; set; }
}
