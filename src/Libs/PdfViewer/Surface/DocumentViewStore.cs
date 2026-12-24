using System.Text.Json;
using System.Windows;
using Common.Core;

namespace PdfViewer;

internal static class DocumentViewStore
{
    public const string Primary = "Primary";
    public const string Second = "Second";
    private const string Prefix = "View.";

    public static string Key(string pane, string session)
    {
        ArgumentException.ThrowIfNullOrEmpty(pane);
        ArgumentException.ThrowIfNullOrEmpty(session);
        return Prefix + pane + "." + session;
    }

    public static async Task LoadAsync(
        UIPersistence store,
        string pane,
        string session,
        DocumentViewState view,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(view);
        var stored = await store.LoadAsync(Key(pane, session), cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(stored))
        {
            view.Clear();
            return;
        }

        var record = JsonSerializer.Deserialize<StoredView>(stored);
        if (record is null)
        {
            view.Clear();
            return;
        }

        var pages = new List<PageViewState>();
        if (record.Pages is not null)
        {
            foreach (var page in record.Pages)
            {
                if (page.Page < 1 || !double.IsFinite(page.Scale) || page.Scale <= 0)
                {
                    continue;
                }

                pages.Add(new PageViewState(page.Page, page.Scale, new Point(page.CenterX, page.CenterY)));
            }
        }

        var mode = record.Mode == (int)DocumentViewMode.Continuous
            ? DocumentViewMode.Continuous
            : DocumentViewMode.SinglePage;
        var position = mode == DocumentViewMode.Continuous
            ? Position.Continuous(record.AnchorPage, record.Zoom, record.OffsetWithinPage, record.HorizontalOffset)
            : Position.SinglePage(record.Page, record.Zoom, new Point(record.CenterX, record.CenterY), record.HorizontalOffset);
        view.Load(position, pages);
    }

    public static Task SaveAsync(
        UIPersistence store,
        string pane,
        string session,
        DocumentViewState view,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(view);
        var pages = view.Snapshot();
        var storedPages = new StoredPage[pages.Count];
        for (var index = 0; index < pages.Count; index++)
        {
            var page = pages[index];
            storedPages[index] = new StoredPage
            {
                Page = page.Page,
                Scale = page.Scale,
                CenterX = page.Center.X,
                CenterY = page.Center.Y
            };
        }

        var position = view.Position;
        var record = new StoredView
        {
            Page = position.Page,
            Zoom = position.Zoom,
            CenterX = position.Center.X,
            CenterY = position.Center.Y,
            Mode = (int)position.Mode,
            AnchorPage = position.AnchorPage,
            OffsetWithinPage = position.OffsetWithinPage,
            HorizontalOffset = position.HorizontalOffset,
            Pages = storedPages
        };
        return store.SaveAsync(Key(pane, session), JsonSerializer.Serialize(record), cancellationToken);
    }

    private sealed class StoredView
    {
        public int Page { get; set; }

        public double Zoom { get; set; }

        public double CenterX { get; set; }

        public double CenterY { get; set; }

        public int Mode { get; set; }

        public int AnchorPage { get; set; }

        public double OffsetWithinPage { get; set; }

        public double HorizontalOffset { get; set; }

        public StoredPage[]? Pages { get; set; }
    }

    private sealed class StoredPage
    {
        public int Page { get; set; }

        public double Scale { get; set; }

        public double CenterX { get; set; }

        public double CenterY { get; set; }
    }
}
