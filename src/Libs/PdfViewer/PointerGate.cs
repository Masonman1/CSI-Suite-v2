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
    private readonly Action _capture;
    private readonly Action<bool> _releaseCapture;
    private readonly Action<TextMarkup> _schedulePlacement;

    public PointerGate(
        Func<IPointerTool> tool,
        PagePane primary,
        Image pageImage,
        CropMode crop,
        CropOverlay cropLayer,
        MarkupMode markup,
        Action applyMarkup,
        Action<TextMarkup, string, bool> openEditor,
        Action capture,
        Action<bool> releaseCapture,
        Action<TextMarkup> schedulePlacement)
    {
        ArgumentNullException.ThrowIfNull(tool);
        ArgumentNullException.ThrowIfNull(primary);
        ArgumentNullException.ThrowIfNull(pageImage);
        ArgumentNullException.ThrowIfNull(crop);
        ArgumentNullException.ThrowIfNull(cropLayer);
        ArgumentNullException.ThrowIfNull(markup);
        ArgumentNullException.ThrowIfNull(applyMarkup);
        ArgumentNullException.ThrowIfNull(openEditor);
        ArgumentNullException.ThrowIfNull(capture);
        ArgumentNullException.ThrowIfNull(releaseCapture);
        ArgumentNullException.ThrowIfNull(schedulePlacement);
        _tool = tool;
        _primary = primary;
        _pageImage = pageImage;
        _crop = crop;
        _cropLayer = cropLayer;
        _markup = markup;
        _applyMarkup = applyMarkup;
        _openEditor = openEditor;
        _capture = capture;
        _releaseCapture = releaseCapture;
        _schedulePlacement = schedulePlacement;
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
        _tool().OnPointerMove(pane, e);
        if (e.Handled || pane != _primary)
        {
            return;
        }

        var pagePoint = _primary.Scale.ToPage(e.GetPosition(_pageImage));
        if (_markup.Move(pagePoint, _primary.Scale.PageSize))
        {
            _applyMarkup();
            e.Handled = true;
            return;
        }

        if (_crop.Move(pagePoint, _primary.Scale.PageSize))
        {
            _crop.Apply(_cropLayer, _primary.Zoom);
            e.Handled = true;
        }
    }

    public void Up(PagePane pane, MouseButtonEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(pane);
        ArgumentNullException.ThrowIfNull(e);
        _tool().OnPointerUp(pane, e);
        if (e.Handled || pane != _primary)
        {
            return;
        }

        if (EndMarkupDrag())
        {
            e.Handled = true;
            return;
        }

        if (EndCropDrag())
        {
            e.Handled = true;
        }
    }

    public void Lost(PagePane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        _tool().OnLostCapture(pane);
        if (pane != _primary)
        {
            return;
        }

        EndMarkupDrag();
        EndCropDrag();
    }

    private bool ClaimDown(PagePane pane, MouseButtonEventArgs e)
    {
        if (pane == _primary && _markup.IsActive && TryPagePoint(e, out var markupPoint))
        {
            if (_markup.TryEdit(markupPoint, _primary.Page, out var existing))
            {
                _openEditor(existing, existing.Text, true);
                return true;
            }

            _markup.Press(markupPoint, _primary.Scale.PageSize);
            _applyMarkup();
            _capture();
            return true;
        }

        if (pane == _primary && _crop.IsActive && TryPagePoint(e, out var pagePoint))
        {
            _crop.Press(
                pagePoint,
                _primary.Scale.PageSize,
                OverlayResources.Get<double>(OverlayResources.HandleSizeKey) / _primary.Zoom);
            _crop.Apply(_cropLayer, _primary.Zoom);
            _capture();
            return true;
        }

        return false;
    }

    private bool EndCropDrag()
    {
        if (!_crop.Release())
        {
            return false;
        }

        _crop.Apply(_cropLayer, _primary.Zoom);
        _releaseCapture(true);
        return true;
    }

    private bool EndMarkupDrag()
    {
        if (!_markup.Release(_primary.Page))
        {
            return false;
        }

        _applyMarkup();
        _releaseCapture(true);
        if (_markup.TakePlacement() is TextMarkup placement)
        {
            _schedulePlacement(placement);
        }

        return true;
    }

    private bool TryPagePoint(MouseEventArgs e, out Point pagePoint)
    {
        return _primary.Scale.TryToPage(_pageImage, e.GetPosition(_pageImage), _primary.Zoom, out pagePoint);
    }
}
