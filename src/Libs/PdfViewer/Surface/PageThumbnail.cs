using System.Windows.Media.Imaging;
using Common.UI;

namespace PdfViewer;

internal sealed class PageThumbnail : ObservableObject
{
    private BitmapSource? _image;
    private bool _hasImage;

    public PageThumbnail(int number)
    {
        Number = number;
    }

    public int Number { get; }

    public BitmapSource? Image => _image;

    public bool HasImage => _hasImage;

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
