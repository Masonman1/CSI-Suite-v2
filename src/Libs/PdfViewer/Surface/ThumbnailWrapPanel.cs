using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace PdfViewer.Surface;

public sealed class ThumbnailWrapPanel : VirtualizingPanel, IScrollInfo
{
    public static readonly DependencyProperty ItemWidthProperty = DependencyProperty.Register(
        nameof(ItemWidth),
        typeof(double),
        typeof(ThumbnailWrapPanel),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty ItemHeightProperty = DependencyProperty.Register(
        nameof(ItemHeight),
        typeof(double),
        typeof(ThumbnailWrapPanel),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty MaxColumnsProperty = DependencyProperty.Register(
        nameof(MaxColumns),
        typeof(double),
        typeof(ThumbnailWrapPanel),
        new FrameworkPropertyMetadata(1d, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty ItemGapProperty = DependencyProperty.Register(
        nameof(ItemGap),
        typeof(double),
        typeof(ThumbnailWrapPanel),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsMeasure));

    private Size _extent;
    private Size _viewport;
    private Point _offset;
    private ScrollViewer? _owner;
    private int _columns = ThumbnailReflow.MinColumns;
    private double _originX;
    private double _slotWidth;
    private double _slotHeight;
    private double _gap;

    public ThumbnailWrapPanel()
    {
        ClipToBounds = true;
    }

    public double ItemWidth
    {
        get => (double)GetValue(ItemWidthProperty);
        set => SetValue(ItemWidthProperty, value);
    }

    public double ItemHeight
    {
        get => (double)GetValue(ItemHeightProperty);
        set => SetValue(ItemHeightProperty, value);
    }

    public double MaxColumns
    {
        get => (double)GetValue(MaxColumnsProperty);
        set => SetValue(MaxColumnsProperty, value);
    }

    public double ItemGap
    {
        get => (double)GetValue(ItemGapProperty);
        set => SetValue(ItemGapProperty, value);
    }

    public bool CanHorizontallyScroll { get; set; }

    public bool CanVerticallyScroll { get; set; }

    public double ExtentWidth => _extent.Width;

    public double ExtentHeight => _extent.Height;

    public double ViewportWidth => _viewport.Width;

    public double ViewportHeight => _viewport.Height;

    public double HorizontalOffset => _offset.X;

    public double VerticalOffset => _offset.Y;

    public ScrollViewer? ScrollOwner
    {
        get => _owner;
        set => _owner = value;
    }

    public void LineUp()
    {
        SetVerticalOffset(VerticalOffset - RowStride());
    }

    public void LineDown()
    {
        SetVerticalOffset(VerticalOffset + RowStride());
    }

    public void LineLeft()
    {
    }

    public void LineRight()
    {
    }

    public void PageUp()
    {
        SetVerticalOffset(VerticalOffset - ViewportHeight);
    }

    public void PageDown()
    {
        SetVerticalOffset(VerticalOffset + ViewportHeight);
    }

    public void PageLeft()
    {
    }

    public void PageRight()
    {
    }

    public void MouseWheelUp()
    {
        if (SystemParameters.WheelScrollLines < 0)
        {
            PageUp();
            return;
        }

        for (var line = 0; line < SystemParameters.WheelScrollLines; line++)
        {
            LineUp();
        }
    }

    public void MouseWheelDown()
    {
        if (SystemParameters.WheelScrollLines < 0)
        {
            PageDown();
            return;
        }

        for (var line = 0; line < SystemParameters.WheelScrollLines; line++)
        {
            LineDown();
        }
    }

    public void MouseWheelLeft()
    {
    }

    public void MouseWheelRight()
    {
    }

    public void SetHorizontalOffset(double offset)
    {
    }

    public void SetVerticalOffset(double offset)
    {
        var max = Math.Max(0, ExtentHeight - ViewportHeight);
        var next = double.IsFinite(offset) ? Math.Clamp(offset, 0, max) : 0;
        if (next == _offset.Y)
        {
            return;
        }

        _offset.Y = next;
        _owner?.InvalidateScrollInfo();
        InvalidateMeasure();
    }

    public Rect MakeVisible(Visual visual, Rect rectangle)
    {
        ArgumentNullException.ThrowIfNull(visual);
        if (visual is not UIElement element)
        {
            return rectangle;
        }

        var bounds = element.TransformToAncestor(this).TransformBounds(rectangle);
        if (bounds.Top < 0)
        {
            SetVerticalOffset(VerticalOffset + bounds.Top);
        }
        else if (bounds.Bottom > ViewportHeight)
        {
            SetVerticalOffset(VerticalOffset + bounds.Bottom - ViewportHeight);
        }

        return rectangle;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var items = ItemsControl.GetItemsOwner(this);
        var slotWidth = ItemWidth;
        var slotHeight = ItemHeight;
        if (items is null || !double.IsFinite(slotWidth) || slotWidth <= 0 || !double.IsFinite(slotHeight) || slotHeight <= 0)
        {
            return availableSize;
        }

        var viewportWidth = ViewportConstraint(availableSize.Width, _viewport.Width, slotWidth);
        var viewportHeight = ViewportConstraint(availableSize.Height, _viewport.Height, slotHeight);
        var gap = Gap();
        _slotWidth = slotWidth;
        _slotHeight = slotHeight;
        _gap = gap;
        _columns = ThumbnailReflow.Columns(viewportWidth, slotWidth, gap, MaxColumnCount());
        var count = items.Items.Count;
        var rows = count == 0 ? 0 : (count + _columns - 1) / _columns;
        var extent = new Size(Math.Max(viewportWidth, ContentWidth(_columns, slotWidth, gap)), ContentHeight(rows, slotHeight, gap));
        UpdateScrollInfo(new Size(viewportWidth, viewportHeight), extent);

        if (count == 0)
        {
            RemoveInternalChildRange(0, InternalChildren.Count);
            return Desired(availableSize, extent);
        }

        var firstIndex = FirstVisibleIndex(count, slotHeight, gap);
        var lastIndex = LastVisibleIndex(count, slotHeight, gap);
        Realize(firstIndex, lastIndex, slotWidth, slotHeight);
        CleanUp(firstIndex, lastIndex);
        return Desired(availableSize, extent);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var generator = ItemContainerGenerator;
        var slotWidth = ItemWidth;
        var slotHeight = ItemHeight;
        var gap = Gap();
        var originX = Math.Max(0, (finalSize.Width - ContentWidth(_columns, slotWidth, gap)) / 2);
        _originX = originX;
        _slotWidth = slotWidth;
        _slotHeight = slotHeight;
        _gap = gap;
        for (var childIndex = 0; childIndex < InternalChildren.Count; childIndex++)
        {
            var child = InternalChildren[childIndex];
            var itemIndex = generator.IndexFromGeneratorPosition(new GeneratorPosition(childIndex, 0));
            if (itemIndex < 0)
            {
                continue;
            }

            var row = itemIndex / _columns;
            var column = itemIndex % _columns;
            var x = originX + column * (slotWidth + gap) - HorizontalOffset;
            var y = row * (slotHeight + gap) - VerticalOffset;
            child.Arrange(new Rect(x, y, slotWidth, slotHeight));
        }

        return finalSize;
    }

    internal ThumbnailLayout ReadLayout()
    {
        var items = ItemsControl.GetItemsOwner(this);
        var count = items?.Items.Count ?? 0;
        var columns = _columns < ThumbnailReflow.MinColumns ? ThumbnailReflow.MinColumns : _columns;
        return new ThumbnailLayout(
            columns,
            count,
            _slotWidth,
            _slotHeight,
            _gap,
            _originX,
            HorizontalOffset,
            VerticalOffset);
    }

    protected override void BringIndexIntoView(int index)
    {
        var items = ItemsControl.GetItemsOwner(this);
        if (items is null || index < 0 || index >= items.Items.Count)
        {
            return;
        }

        var slotHeight = ItemHeight;
        if (!double.IsFinite(slotHeight) || slotHeight <= 0)
        {
            return;
        }

        var columns = _columns < ThumbnailReflow.MinColumns ? ThumbnailReflow.MinColumns : _columns;
        var row = index / columns;
        var top = row * (slotHeight + Gap());
        var bottom = top + slotHeight;
        if (top < VerticalOffset)
        {
            SetVerticalOffset(top);
            return;
        }

        if (bottom > VerticalOffset + ViewportHeight)
        {
            SetVerticalOffset(bottom - ViewportHeight);
        }
    }

    protected override void OnItemsChanged(object sender, ItemsChangedEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);
        switch (args.Action)
        {
            case System.Collections.Specialized.NotifyCollectionChangedAction.Remove:
            case System.Collections.Specialized.NotifyCollectionChangedAction.Replace:
            case System.Collections.Specialized.NotifyCollectionChangedAction.Move:
                RemoveInternalChildRange(args.Position.Index, args.ItemUICount);
                break;
        }

        InvalidateMeasure();
    }

    private void Realize(int firstIndex, int lastIndex, double slotWidth, double slotHeight)
    {
        var generator = ItemContainerGenerator;
        var start = generator.GeneratorPositionFromIndex(firstIndex);
        var childIndex = start.Offset == 0 ? start.Index : start.Index + 1;
        using (generator.StartAt(start, GeneratorDirection.Forward, true))
        {
            for (var itemIndex = firstIndex; itemIndex <= lastIndex; itemIndex++, childIndex++)
            {
                var child = (UIElement)generator.GenerateNext(out var newlyRealized);
                if (newlyRealized || childIndex >= InternalChildren.Count || !ReferenceEquals(InternalChildren[childIndex], child))
                {
                    if (childIndex >= InternalChildren.Count)
                    {
                        AddInternalChild(child);
                    }
                    else
                    {
                        InsertInternalChild(childIndex, child);
                    }

                    generator.PrepareItemContainer(child);
                }

                child.Measure(new Size(slotWidth, slotHeight));
            }
        }
    }

    private void CleanUp(int firstIndex, int lastIndex)
    {
        var generator = ItemContainerGenerator;
        var recycling = VirtualizingPanel.GetVirtualizationMode(this) == VirtualizationMode.Recycling;
        for (var childIndex = InternalChildren.Count - 1; childIndex >= 0; childIndex--)
        {
            var position = new GeneratorPosition(childIndex, 0);
            var itemIndex = generator.IndexFromGeneratorPosition(position);
            if (itemIndex >= firstIndex && itemIndex <= lastIndex)
            {
                continue;
            }

            if (recycling && generator is IRecyclingItemContainerGenerator recycler)
            {
                recycler.Recycle(position, 1);
            }
            else
            {
                generator.Remove(position, 1);
            }

            RemoveInternalChildRange(childIndex, 1);
        }
    }

    private int FirstVisibleIndex(int count, double slotHeight, double gap)
    {
        var firstRow = (int)Math.Floor(VerticalOffset / (slotHeight + gap));
        if (firstRow < 0)
        {
            firstRow = 0;
        }

        var firstIndex = firstRow * _columns;
        if (firstIndex >= count)
        {
            firstIndex = Math.Max(0, count - 1);
        }

        return firstIndex;
    }

    private int LastVisibleIndex(int count, double slotHeight, double gap)
    {
        var lastRow = (int)Math.Ceiling((VerticalOffset + ViewportHeight) / (slotHeight + gap));
        if (lastRow < 0)
        {
            lastRow = 0;
        }

        var lastIndex = ((lastRow + 1) * _columns) - 1;
        if (lastIndex >= count)
        {
            lastIndex = count - 1;
        }

        if (lastIndex < 0)
        {
            lastIndex = 0;
        }

        return lastIndex;
    }

    private void UpdateScrollInfo(Size viewport, Size extent)
    {
        var changed = viewport != _viewport || extent != _extent;
        _viewport = viewport;
        _extent = extent;
        var max = Math.Max(0, ExtentHeight - ViewportHeight);
        if (_offset.Y > max)
        {
            _offset.Y = max;
            changed = true;
        }

        if (changed)
        {
            _owner?.InvalidateScrollInfo();
        }
    }

    private int MaxColumnCount()
    {
        var max = (int)Math.Floor(MaxColumns);
        return max < ThumbnailReflow.MinColumns ? ThumbnailReflow.MinColumns : max;
    }

    private double Gap()
    {
        var gap = ItemGap;
        if (!double.IsFinite(gap) || gap < 0)
        {
            return 0;
        }

        return gap;
    }

    private double RowStride()
    {
        var slotHeight = ItemHeight;
        if (!double.IsFinite(slotHeight) || slotHeight <= 0)
        {
            return 0;
        }

        return slotHeight + Gap();
    }

    private static double ContentWidth(int columns, double slotWidth, double gap)
    {
        if (columns <= 0)
        {
            return 0;
        }

        return columns * slotWidth + (columns - 1) * gap;
    }

    private static double ContentHeight(int rows, double slotHeight, double gap)
    {
        if (rows <= 0)
        {
            return 0;
        }

        return rows * slotHeight + (rows - 1) * gap;
    }

    private static double ViewportConstraint(double available, double previous, double fallback)
    {
        if (double.IsFinite(available) && available > 0)
        {
            return available;
        }

        if (double.IsFinite(previous) && previous > 0)
        {
            return previous;
        }

        return fallback;
    }

    private static Size Desired(Size availableSize, Size extent)
    {
        return new Size(
            double.IsInfinity(availableSize.Width) ? extent.Width : availableSize.Width,
            double.IsInfinity(availableSize.Height) ? extent.Height : availableSize.Height);
    }
}
