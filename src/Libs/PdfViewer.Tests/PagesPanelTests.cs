using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using Common.UI;
using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class PagesPanelTests
{
    [Fact]
    public void Pages_panel_does_not_depend_on_SurfaceHostWindow()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var panel = typeof(PagesPanel);
        foreach (var field in panel.GetFields(flags))
        {
            Assert.False(IsHostType(field.FieldType), "PagesPanel field " + field.Name);
        }

        foreach (var property in panel.GetProperties(flags))
        {
            Assert.False(IsHostType(property.PropertyType), "PagesPanel property " + property.Name);
        }

        foreach (var constructor in panel.GetConstructors(flags))
        {
            foreach (var parameter in constructor.GetParameters())
            {
                Assert.False(IsHostType(parameter.ParameterType), "PagesPanel constructor");
            }
        }

        foreach (var method in panel.GetMethods(flags))
        {
            Assert.False(IsHostType(method.ReturnType), "PagesPanel method " + method.Name);
            foreach (var parameter in method.GetParameters())
            {
                Assert.False(IsHostType(parameter.ParameterType), "PagesPanel method " + method.Name);
            }
        }
    }

    [Fact]
    public void Pages_panel_reports_through_the_supplied_callback()
    {
        ViewerTestHost.Run(() =>
        {
            var window = new Window
            {
                Width = 240,
                Height = 320
            };
            ThemeManager.Apply(window.Resources);
            var list = new ListBox();
            window.Content = list;
            string? fault = null;
            try
            {
                window.Show();
                window.UpdateLayout();
                var panel = new PagesPanel(list, () => list, window, () => null, message => fault = message);
                Assert.IsNotType<SurfaceHostWindow>(window);
                var report = typeof(PagesPanel).GetMethod("Report", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.NotNull(report);
                report.Invoke(panel, ["The file could not be read."]);
                Assert.Equal("The file could not be read.", fault);
            }
            finally
            {
                window.Content = null;
                window.Close();
            }
        });
    }

    private static bool IsHostType(Type type)
    {
        return type == typeof(SurfaceHostWindow);
    }
}
