namespace PdfViewer;

public sealed class PdfBookmark
{
    public const string DefaultTitle = "Bookmark";

    internal PdfBookmark(string title, int? page, IReadOnlyList<PdfBookmark> children)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(children);
        if (page is < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        Title = title;
        Page = page;
        Children = children;
    }

    public string Title { get; }

    // 1-based page in the open document. Null when this item does not open one.
    public int? Page { get; }

    public IReadOnlyList<PdfBookmark> Children { get; }

    internal PdfBookmark WithTitle(string title)
    {
        return new PdfBookmark(title, Page, Children);
    }

    internal PdfBookmark WithPage(int? page)
    {
        return new PdfBookmark(Title, page, Children);
    }

    internal PdfBookmark WithChildren(IReadOnlyList<PdfBookmark> children)
    {
        return new PdfBookmark(Title, Page, children);
    }

    internal static IReadOnlyList<PdfBookmark> InsertAfter(
        IReadOnlyList<PdfBookmark> roots,
        IReadOnlyList<int>? path,
        PdfBookmark item)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(item);
        if (path is null || path.Count == 0)
        {
            var appended = new PdfBookmark[roots.Count + 1];
            for (var index = 0; index < roots.Count; index++)
            {
                appended[index] = roots[index];
            }

            appended[roots.Count] = item;
            return appended;
        }

        return InsertAfter(roots, path, 0, item);
    }

    internal static IReadOnlyList<PdfBookmark> Rename(
        IReadOnlyList<PdfBookmark> roots,
        IReadOnlyList<int> path,
        string title)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(title);
        return Replace(roots, path, 0, bookmark => bookmark.WithTitle(title));
    }

    internal static IReadOnlyList<PdfBookmark> Delete(IReadOnlyList<PdfBookmark> roots, IReadOnlyList<int> path)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(path);
        return Delete(roots, path, 0);
    }

    internal static IReadOnlyList<PdfBookmark> MoveUp(IReadOnlyList<PdfBookmark> roots, IReadOnlyList<int> path)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(path);
        return Move(roots, path, 0, -1);
    }

    internal static IReadOnlyList<PdfBookmark> MoveDown(IReadOnlyList<PdfBookmark> roots, IReadOnlyList<int> path)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(path);
        return Move(roots, path, 0, 1);
    }

    internal static IReadOnlyList<PdfBookmark> Indent(IReadOnlyList<PdfBookmark> roots, IReadOnlyList<int> path)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(path);
        return Indent(roots, path, 0);
    }

    internal static IReadOnlyList<PdfBookmark> Outdent(IReadOnlyList<PdfBookmark> roots, IReadOnlyList<int> path)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(path);
        if (path.Count < 2)
        {
            throw new ArgumentOutOfRangeException(nameof(path));
        }

        return Outdent(roots, path, 0);
    }

    internal static IReadOnlyList<PdfBookmark> SetDestination(
        IReadOnlyList<PdfBookmark> roots,
        IReadOnlyList<int> path,
        int page)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(path);
        return Replace(roots, path, 0, bookmark => bookmark.WithPage(page));
    }

    internal static PdfBookmark At(IReadOnlyList<PdfBookmark> roots, IReadOnlyList<int> path)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(path);
        if (path.Count == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(path));
        }

        IReadOnlyList<PdfBookmark> level = roots;
        PdfBookmark? current = null;
        for (var depth = 0; depth < path.Count; depth++)
        {
            var index = path[depth];
            if (index < 0 || index >= level.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(path));
            }

            current = level[index];
            level = current.Children;
        }

        return current!;
    }

    private static IReadOnlyList<PdfBookmark> InsertAfter(
        IReadOnlyList<PdfBookmark> level,
        IReadOnlyList<int> path,
        int depth,
        PdfBookmark item)
    {
        var index = Index(level, path, depth);
        if (depth == path.Count - 1)
        {
            var inserted = new PdfBookmark[level.Count + 1];
            var written = 0;
            for (var cursor = 0; cursor < level.Count; cursor++)
            {
                inserted[written++] = level[cursor];
                if (cursor == index)
                {
                    inserted[written++] = item;
                }
            }

            return inserted;
        }

        return ReplaceAt(level, index, level[index].WithChildren(InsertAfter(level[index].Children, path, depth + 1, item)));
    }

    private static IReadOnlyList<PdfBookmark> Replace(
        IReadOnlyList<PdfBookmark> level,
        IReadOnlyList<int> path,
        int depth,
        Func<PdfBookmark, PdfBookmark> replace)
    {
        var index = Index(level, path, depth);
        if (depth == path.Count - 1)
        {
            return ReplaceAt(level, index, replace(level[index]));
        }

        var child = level[index];
        return ReplaceAt(level, index, child.WithChildren(Replace(child.Children, path, depth + 1, replace)));
    }

    private static IReadOnlyList<PdfBookmark> Delete(IReadOnlyList<PdfBookmark> level, IReadOnlyList<int> path, int depth)
    {
        var index = Index(level, path, depth);
        if (depth == path.Count - 1)
        {
            if (level.Count == 1)
            {
                return [];
            }

            var kept = new PdfBookmark[level.Count - 1];
            var written = 0;
            for (var cursor = 0; cursor < level.Count; cursor++)
            {
                if (cursor == index)
                {
                    continue;
                }

                kept[written++] = level[cursor];
            }

            return kept;
        }

        var child = level[index];
        return ReplaceAt(level, index, child.WithChildren(Delete(child.Children, path, depth + 1)));
    }

    private static IReadOnlyList<PdfBookmark> Move(
        IReadOnlyList<PdfBookmark> level,
        IReadOnlyList<int> path,
        int depth,
        int delta)
    {
        var index = Index(level, path, depth);
        if (depth == path.Count - 1)
        {
            var target = index + delta;
            if (target < 0 || target >= level.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(path));
            }

            var moved = new PdfBookmark[level.Count];
            for (var cursor = 0; cursor < level.Count; cursor++)
            {
                moved[cursor] = level[cursor];
            }

            moved[index] = level[target];
            moved[target] = level[index];
            return moved;
        }

        var child = level[index];
        return ReplaceAt(level, index, child.WithChildren(Move(child.Children, path, depth + 1, delta)));
    }

    private static IReadOnlyList<PdfBookmark> Indent(IReadOnlyList<PdfBookmark> level, IReadOnlyList<int> path, int depth)
    {
        var index = Index(level, path, depth);
        if (depth == path.Count - 1)
        {
            if (index < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(path));
            }

            var previous = level[index - 1];
            var children = new PdfBookmark[previous.Children.Count + 1];
            for (var cursor = 0; cursor < previous.Children.Count; cursor++)
            {
                children[cursor] = previous.Children[cursor];
            }

            children[previous.Children.Count] = level[index];
            var indented = new PdfBookmark[level.Count - 1];
            var written = 0;
            for (var cursor = 0; cursor < level.Count; cursor++)
            {
                if (cursor == index)
                {
                    continue;
                }

                indented[written] = cursor == index - 1 ? previous.WithChildren(children) : level[cursor];
                written++;
            }

            return indented;
        }

        var child = level[index];
        return ReplaceAt(level, index, child.WithChildren(Indent(child.Children, path, depth + 1)));
    }

    private static IReadOnlyList<PdfBookmark> Outdent(IReadOnlyList<PdfBookmark> level, IReadOnlyList<int> path, int depth)
    {
        var index = Index(level, path, depth);
        if (depth == path.Count - 2)
        {
            var parent = level[index];
            var childIndex = path[depth + 1];
            if (childIndex < 0 || childIndex >= parent.Children.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(path));
            }

            var promoted = parent.Children[childIndex];
            var remaining = new PdfBookmark[parent.Children.Count - 1];
            var written = 0;
            for (var cursor = 0; cursor < parent.Children.Count; cursor++)
            {
                if (cursor == childIndex)
                {
                    continue;
                }

                remaining[written++] = parent.Children[cursor];
            }

            var outdented = new PdfBookmark[level.Count + 1];
            written = 0;
            for (var cursor = 0; cursor < level.Count; cursor++)
            {
                if (cursor == index)
                {
                    outdented[written++] = parent.WithChildren(remaining.Length == 0 ? [] : remaining);
                    outdented[written++] = promoted;
                    continue;
                }

                outdented[written++] = level[cursor];
            }

            return outdented;
        }

        var child = level[index];
        return ReplaceAt(level, index, child.WithChildren(Outdent(child.Children, path, depth + 1)));
    }

    private static IReadOnlyList<PdfBookmark> ReplaceAt(IReadOnlyList<PdfBookmark> level, int index, PdfBookmark item)
    {
        var copy = new PdfBookmark[level.Count];
        for (var cursor = 0; cursor < level.Count; cursor++)
        {
            copy[cursor] = cursor == index ? item : level[cursor];
        }

        return copy;
    }

    private static int Index(IReadOnlyList<PdfBookmark> level, IReadOnlyList<int> path, int depth)
    {
        if (depth >= path.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(path));
        }

        var index = path[depth];
        if (index < 0 || index >= level.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(path));
        }

        return index;
    }
}
