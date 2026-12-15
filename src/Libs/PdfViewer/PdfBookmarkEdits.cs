namespace PdfViewer;

internal static class PdfBookmarkEdits
{
    public static bool CanReparent(
        IReadOnlyList<PdfBookmark> roots,
        PdfBookmark target,
        PdfBookmark? parent)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(target);
        if (!Contains(roots, target))
        {
            return false;
        }

        if (parent is null)
        {
            return true;
        }

        return Contains(roots, parent) && !Contains(target, parent);
    }

    public static IReadOnlyList<PdfBookmark> Rename(
        IReadOnlyList<PdfBookmark> roots,
        PdfBookmark target,
        string title)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(title);
        var found = false;
        var next = Map(roots, node =>
        {
            if (!ReferenceEquals(node, target))
            {
                return node;
            }

            found = true;
            return new PdfBookmark(title, node.Page, node.Children);
        });
        if (!found)
        {
            throw new ArgumentException("Bookmark is not in the tree.", nameof(target));
        }

        return next;
    }

    public static IReadOnlyList<PdfBookmark> Delete(IReadOnlyList<PdfBookmark> roots, PdfBookmark target)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(target);
        var found = false;
        var next = Remove(roots, target, ref found);
        if (!found)
        {
            throw new ArgumentException("Bookmark is not in the tree.", nameof(target));
        }

        return next;
    }

    public static IReadOnlyList<PdfBookmark> Add(
        IReadOnlyList<PdfBookmark> roots,
        PdfBookmark? parent,
        string title,
        int? page)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(title);
        var child = new PdfBookmark(title, page, Array.Empty<PdfBookmark>());
        if (parent is null)
        {
            var next = new List<PdfBookmark>(roots.Count + 1);
            next.AddRange(roots);
            next.Add(child);
            return next;
        }

        var found = false;
        var appended = Append(roots, parent, child, ref found);
        if (!found)
        {
            throw new ArgumentException("Bookmark is not in the tree.", nameof(parent));
        }

        return appended;
    }

    public static IReadOnlyList<PdfBookmark> Reparent(
        IReadOnlyList<PdfBookmark> roots,
        PdfBookmark target,
        PdfBookmark? parent)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(target);
        if (parent is not null && Contains(target, parent))
        {
            throw new InvalidOperationException("A bookmark cannot be moved under itself.");
        }

        if (parent is null)
        {
            var found = false;
            var removed = Remove(roots, target, ref found);
            if (!found)
            {
                throw new ArgumentException("Bookmark is not in the tree.", nameof(target));
            }

            var next = new List<PdfBookmark>(removed.Count + 1);
            next.AddRange(removed);
            next.Add(target);
            return next;
        }

        var foundTarget = false;
        var foundParent = false;
        var moved = Move(roots, target, parent, ref foundTarget, ref foundParent);
        if (!foundTarget)
        {
            throw new ArgumentException("Bookmark is not in the tree.", nameof(target));
        }

        if (!foundParent)
        {
            throw new ArgumentException("Bookmark is not in the tree.", nameof(parent));
        }

        return moved;
    }

    private static IReadOnlyList<PdfBookmark> Move(
        IReadOnlyList<PdfBookmark> nodes,
        PdfBookmark target,
        PdfBookmark parent,
        ref bool foundTarget,
        ref bool foundParent)
    {
        var next = new List<PdfBookmark>(nodes.Count);
        var changed = false;
        foreach (var node in nodes)
        {
            if (ReferenceEquals(node, target))
            {
                foundTarget = true;
                changed = true;
                continue;
            }

            var children = Move(node.Children, target, parent, ref foundTarget, ref foundParent);
            var current = ReferenceEquals(children, node.Children)
                ? node
                : new PdfBookmark(node.Title, node.Page, children);
            if (ReferenceEquals(node, parent))
            {
                var withChild = new List<PdfBookmark>(current.Children.Count + 1);
                withChild.AddRange(current.Children);
                withChild.Add(target);
                current = new PdfBookmark(node.Title, node.Page, withChild);
                foundParent = true;
                changed = true;
            }
            else if (!ReferenceEquals(current, node))
            {
                changed = true;
            }

            next.Add(current);
        }

        return changed ? next : nodes;
    }

    private static IReadOnlyList<PdfBookmark> Map(
        IReadOnlyList<PdfBookmark> nodes,
        Func<PdfBookmark, PdfBookmark> replace)
    {
        var next = new List<PdfBookmark>(nodes.Count);
        var changed = false;
        foreach (var node in nodes)
        {
            var replacement = replace(node);
            if (!ReferenceEquals(replacement, node))
            {
                next.Add(replacement);
                changed = true;
                continue;
            }

            var children = Map(node.Children, replace);
            if (!ReferenceEquals(children, node.Children))
            {
                next.Add(new PdfBookmark(node.Title, node.Page, children));
                changed = true;
            }
            else
            {
                next.Add(node);
            }
        }

        return changed ? next : nodes;
    }

    private static IReadOnlyList<PdfBookmark> Remove(
        IReadOnlyList<PdfBookmark> nodes,
        PdfBookmark target,
        ref bool found)
    {
        var next = new List<PdfBookmark>(nodes.Count);
        var changed = false;
        foreach (var node in nodes)
        {
            if (ReferenceEquals(node, target))
            {
                found = true;
                changed = true;
                continue;
            }

            var children = Remove(node.Children, target, ref found);
            if (!ReferenceEquals(children, node.Children))
            {
                next.Add(new PdfBookmark(node.Title, node.Page, children));
                changed = true;
            }
            else
            {
                next.Add(node);
            }
        }

        return changed ? next : nodes;
    }

    private static IReadOnlyList<PdfBookmark> Append(
        IReadOnlyList<PdfBookmark> nodes,
        PdfBookmark parent,
        PdfBookmark child,
        ref bool found)
    {
        var next = new List<PdfBookmark>(nodes.Count);
        var changed = false;
        foreach (var node in nodes)
        {
            if (ReferenceEquals(node, parent))
            {
                var children = new List<PdfBookmark>(node.Children.Count + 1);
                children.AddRange(node.Children);
                children.Add(child);
                next.Add(new PdfBookmark(node.Title, node.Page, children));
                found = true;
                changed = true;
                continue;
            }

            var nested = Append(node.Children, parent, child, ref found);
            if (!ReferenceEquals(nested, node.Children))
            {
                next.Add(new PdfBookmark(node.Title, node.Page, nested));
                changed = true;
            }
            else
            {
                next.Add(node);
            }
        }

        return changed ? next : nodes;
    }

    private static bool Contains(IReadOnlyList<PdfBookmark> nodes, PdfBookmark target)
    {
        foreach (var node in nodes)
        {
            if (Contains(node, target))
            {
                return true;
            }
        }

        return false;
    }

    internal static bool Contains(PdfBookmark node, PdfBookmark target)
    {
        if (ReferenceEquals(node, target))
        {
            return true;
        }

        foreach (var child in node.Children)
        {
            if (Contains(child, target))
            {
                return true;
            }
        }

        return false;
    }
}
