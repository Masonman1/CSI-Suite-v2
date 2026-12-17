using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;

namespace PdfViewer;

public sealed partial class MarkupPropertyBar : UserControl
{
    public const double IntegerStep = 1;
    public const double ThicknessMinimum = IntegerStep;
    public const double ThicknessMaximum = 100;
    public static readonly double OpacityMinimum = MarkupPropertySurface.OpacityMinimum;
    public static readonly double OpacityMaximum = MarkupPropertySurface.OpacityMaximum;

    public static readonly DependencyProperty SurfaceProperty = DependencyProperty.Register(
        nameof(Surface),
        typeof(MarkupPropertySurface),
        typeof(MarkupPropertyBar),
        new PropertyMetadata(null));

    public static readonly DependencyProperty ToolProperty = DependencyProperty.Register(
        nameof(Tool),
        typeof(MarkupToolState),
        typeof(MarkupPropertyBar),
        new PropertyMetadata(null));

    public MarkupPropertyBar()
    {
        InitializeComponent();
        LoadFontFamilies();
    }

    public MarkupPropertySurface? Surface
    {
        get => (MarkupPropertySurface?)GetValue(SurfaceProperty);
        set => SetValue(SurfaceProperty, value);
    }

    public MarkupToolState? Tool
    {
        get => (MarkupToolState?)GetValue(ToolProperty);
        set => SetValue(ToolProperty, value);
    }

    internal void ApplyDialog(System.Windows.Forms.ColorDialog dialog)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        if (Surface is null)
        {
            return;
        }

        Surface.Color = MarkupColorDialog.Read(dialog);
    }

    private void OnStopClick(object sender, RoutedEventArgs e)
    {
        if (Tool?.Stop.CanExecute(null) == true)
        {
            Tool.Stop.Execute(null);
        }
    }

    private void OnSwatchClick(object sender, RoutedEventArgs e)
    {
        if (Surface is null)
        {
            return;
        }

        Pick(Surface.Color, color => Surface.Color = color);
    }

    private void OnTextSwatchClick(object sender, RoutedEventArgs e)
    {
        if (Surface is null)
        {
            return;
        }

        Pick(Surface.TextColor, color => Surface.TextColor = color);
    }

    private void OnFillSwatchClick(object sender, RoutedEventArgs e)
    {
        if (Surface is null)
        {
            return;
        }

        Pick(Surface.FillColor, color => Surface.FillColor = color);
    }

    private static void Pick(Color current, Action<Color> apply)
    {
        using var dialog = MarkupColorDialog.Create(current);
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        apply(MarkupColorDialog.Read(dialog));
    }

    private void OnEndsChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Surface is null || sender is not Selector box || box.SelectedItem is not ArrowEnds ends)
        {
            return;
        }

        Surface.Ends = ends;
    }

    private void OnHeadChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Surface is null || sender is not Selector box || box.SelectedItem is not ArrowHead head)
        {
            return;
        }

        Surface.Head = head;
    }

    private void OnFontFamilyChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Surface is null || sender is not Selector box || box.SelectedItem is not string family || family.Length == 0)
        {
            return;
        }

        Surface.FontFamily = family;
    }

    private void OnAlignmentChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Surface is null || sender is not Selector box || box.SelectedItem is not TextAlignment alignment)
        {
            return;
        }

        Surface.Alignment = alignment;
    }

    private void OnShapeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Surface is null || sender is not Selector box || box.SelectedItem is not CloudShape shape)
        {
            return;
        }

        Surface.Shape = shape;
    }

    private void OnNumberLostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is not TextBox box)
        {
            return;
        }

        var expression = BindingOperations.GetBindingExpression(box, TextBox.TextProperty);
        expression?.UpdateSource();
        expression?.UpdateTarget();
    }

    private void LoadFontFamilies()
    {
        var seen = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
        var names = new List<string>();
        foreach (var family in Fonts.SystemFontFamilies)
        {
            var name = family.Source;
            if (name.Length == 0 || !seen.Add(name))
            {
                continue;
            }

            names.Add(name);
        }

        names.Sort(StringComparer.CurrentCultureIgnoreCase);
        foreach (var name in names)
        {
            FontFamilyBox.Items.Add(name);
        }
    }
}
