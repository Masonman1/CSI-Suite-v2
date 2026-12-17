using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace PdfViewer;

internal sealed class PointerGate
{
    private readonly Func<IPointerTool> _tool;
    private readonly PagePane _primary;
    private readonly Image _pageImage;
    private readonly CropMode _crop;
    private readonly CropOverlay _cropLayer;
    private readonly MarkupMode _markup;
    private readonly Action _applyMarkup;
    private readonly Action<TextMarkup, string, bool> _openEditor;
    private readonly Action<TextMarkup> _schedulePlacement;
    private readonly Func<bool> _extend;
    private readonly Func<IReadOnlyList<Rect>> _glyphs;

    public PointerGate(
        Func<IPointerTool> tool,
        PagePane primary,
        Image pageImage,
        CropMode crop,
        CropOverlay cropLayer,
        MarkupMode markup,
        Action applyMarkup,
        Action<TextMarkup, string, bool> openEditor,
        Action<TextMarkup> schedulePlacement,
        Func<bool> extend,
        Func<IReadOnlyList<Rect>> glyphs)
    {
        ArgumentNullException.ThrowIfNull(tool);
        ArgumentNullException.ThrowIfNull(primary);
        ArgumentNullException.ThrowIfNull(pageImage);
        ArgumentNullException.ThrowIfNull(crop);
        ArgumentNullException.ThrowIfNull(cropLayer);
        ArgumentNullException.ThrowIfNull(markup);
        ArgumentNullException.ThrowIfNull(applyMarkup);
        ArgumentNullException.ThrowIfNull(openEditor);
        ArgumentNullException.ThrowIfNull(schedulePlacement);
        ArgumentNullException.ThrowIfNull(extend);
        ArgumentNullException.ThrowIfNull(glyphs);
        _tool = tool;
        _primary = primary;
        _pageImage = pageImage;
        _crop = crop;
        _cropLayer = cropLayer;
        _markup = markup;
        _applyMarkup = applyMarkup;
        _openEditor = openEditor;
        _schedulePlacement = schedulePlacement;
        _extend = extend;
        _glyphs = glyphs;
    }

    public void Down(PagePane pane, MouseButtonEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(pane);
        ArgumentNullException.ThrowIfNull(e);
        if (ClaimDown(pane, e))
        {
            e.Handled = true;
            return;
        }

        _tool().OnPointerDown(pane, e);
    }

    public void Move(PagePane pane, MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(pane);
        ArgumentNullException.ThrowIfNull(e);
        if (MovePrimary(pane, e))
        {
            e.Handled = true;
            return;
        }

        _tool().OnPointerMove(pane, e);
    }

    public void Up(PagePane pane, MouseButtonEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(pane);
        ArgumentNullException.ThrowIfNull(e);
        if (EndPrimary(pane))
        {
            e.Handled = true;
            return;
        }

        _tool().OnPointerUp(pane, e);
    }

    public void RightDown(PagePane pane, MouseButtonEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(pane);
        ArgumentNullException.ThrowIfNull(e);
        if (pane != _primary || !TryPagePoint(e, out var pagePoint))
        {
            return;
        }

        if (!_markup.AddLeader(pagePoint, _primary.Scale.PageSize, _primary.Page))
        {
            return;
        }

        e.Handled = true;
        _applyMarkup();
    }

    public void RightUp(PagePane pane, MouseButtonEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(pane);
        ArgumentNullException.ThrowIfNull(e);
        if (pane == _primary && _markup.CalloutMenuPending)
        {
            e.Handled = true;
        }
    }

    public void Lost(PagePane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (EndPrimary(pane))
        {
            return;
        }

        _tool().OnLostCapture(pane);
    }

    private bool ClaimDown(PagePane pane, MouseButtonEventArgs e)
    {
        if (pane == _primary && TryPagePoint(e, out var markupPoint))
        {
            if (_markup.IsActive && _markup.TryEdit(markupPoint, _primary.Page, out var existing))
            {
                _openEditor(existing, existing.Text, true);
                return true;
            }

            if ((_markup.IsActive || !_crop.IsActive)
                && _markup.Press(markupPoint, _primary.Scale.PageSize, _primary.Page, HandleSize(), e.ClickCount))
            {
                _applyMarkup();
                _primary.Viewport.CaptureMouse();
                return true;
            }
        }

        if (pane == _primary && _crop.IsActive && TryPagePoint(e, out var pagePoint))
        {
            _crop.Press(
                pagePoint,
                _primary.Scale.PageSize,
                OverlayResources.Get<double>(OverlayResources.HandleSizeKey) / _primary.Zoom);
            _crop.Apply(_cropLayer, _primary.Zoom);
            _primary.Viewport.CaptureMouse();
            return true;
        }

        return false;
    }

    private bool MovePrimary(PagePane pane, MouseEventArgs e)
    {
        if (pane != _primary)
        {
            return false;
        }

        var pagePoint = _primary.Scale.ToPage(e.GetPosition(_pageImage));
        if (_markup.Move(pagePoint, _primary.Scale.PageSize))
        {
            _applyMarkup();
            return true;
        }

        if (_crop.Move(pagePoint, _primary.Scale.PageSize))
        {
            _crop.Apply(_cropLayer, _primary.Zoom);
            return true;
        }

        return false;
    }

    private bool EndPrimary(PagePane pane)
    {
        if (pane != _primary)
        {
            return false;
        }

        if (EndMarkupDrag())
        {
            return true;
        }

        return EndCropDrag();
    }

    private bool EndCropDrag()
    {
        if (!_crop.Release())
        {
            return false;
        }

        _crop.Apply(_cropLayer, _primary.Zoom);
        _primary.ReleaseCapture();
        return true;
    }

    private bool EndMarkupDrag()
    {
        if (!_markup.Release(_primary.Page, _extend(), _glyphs()))
        {
            return false;
        }

        _applyMarkup();
        _primary.ReleaseCapture();
        if (_markup.TakePlacement() is TextMarkup placement)
        {
            _schedulePlacement(placement);
        }

        if (_markup.TakeTypewriterEdit() is TextMarkup edit)
        {
            _openEditor(edit, edit.Text, true);
        }

        return true;
    }

    private bool TryPagePoint(MouseEventArgs e, out Point pagePoint)
    {
        return _primary.Scale.TryToPage(_pageImage, e.GetPosition(_pageImage), _primary.Zoom, out pagePoint);
    }

    private double HandleSize()
    {
        var zoom = _primary.Zoom <= 0 ? 1 : _primary.Zoom;
        return OverlayResources.Get<double>(OverlayResources.HandleSizeKey) / zoom;
    }
}
