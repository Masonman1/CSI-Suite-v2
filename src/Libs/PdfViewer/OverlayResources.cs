using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal static class OverlayResources
{
    internal const string CropBrushKey = "Overlay.Crop";
    internal const string HighlightOpacityKey = "Overlay.HighlightOpacity";
    internal const string HighlightStrokeKey = "Overlay.HighlightStroke";
    internal const string HandleStrokeKey = "Overlay.HandleStroke";
    internal const string HandleFillKey = "Overlay.HandleFill";
    internal const string HandleSizeKey = "Overlay.HandleSize";
    internal const string PenWidthKey = "Overlay.PenWidth";
    internal const string FontFamilyKey = "Overlay.FontFamily";
    internal const string StampWidthKey = "Overlay.StampWidth";
    internal const string StampHeightKey = "Overlay.StampHeight";
    internal const string StampPadFractionKey = "Overlay.StampPadFraction";
    internal const string StampPadInchesKey = "Overlay.StampPadInches";
    internal const string StampLabelSizeKey = "Overlay.StampLabelSize";
    internal const string StampInkKey = "Overlay.StampInk";
    internal const string SelectionKey = "Overlay.Selection";
    internal const string SelectionExtraKey = "Overlay.SelectionExtra";
    internal const string TextPadKey = "Overlay.TextPad";
    internal const string CalloutWidthKey = "Overlay.CalloutWidth";
    internal const string CalloutHeightKey = "Overlay.CalloutHeight";
    internal const string CalloutPadKey = "Overlay.CalloutPad";
    internal const string PageFillKey = "Overlay.PageFill";

    private const string PackUri = "/PdfViewer;component/OverlayResources.xaml";

    private static readonly Lazy<IReadOnlyDictionary<string, object>> Values = new(Load);

    internal static T Get<T>(string key) => (T)Values.Value[key];

    private static IReadOnlyDictionary<string, object> Load()
    {
        var resources = new ResourceDictionary
        {
            Source = new Uri(PackUri, UriKind.Relative)
        };
        var values = new Dictionary<string, object>(resources.Count);
        foreach (var key in resources.Keys)
        {
            var value = resources[key];
            if (value is Freezable freezable && freezable.CanFreeze)
            {
                freezable.Freeze();
            }

            values.Add((string)key, value);
        }

        return values;
    }
}
