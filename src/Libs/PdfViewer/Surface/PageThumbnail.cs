using System.Windows.Media.Imaging;
using Common.UI;

namespace PdfViewer;

internal sealed class PageThumbnail : ObservableObject
{
    private BitmapSource? _image;
    private bool _hasImage;
    private int _number;

    public PageThumbnail(int identity)
    {
        Identity = identity;
        _number = identity;
    }

    public int Identity { get; }

    public int Number => _number;

    public BitmapSource? Image => _image;

    public bool HasImage => _hasImage;

    public void Renumber(int number)
    {
        SetField(ref _number, number, nameof(Number));
    }

    public void Apply(BitmapSource image)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (_image is not null)
        {
            return;
        }

        SetField(ref _image, image, nameof(Image));
        SetField(ref _hasImage, true, nameof(HasImage));
    }
}
