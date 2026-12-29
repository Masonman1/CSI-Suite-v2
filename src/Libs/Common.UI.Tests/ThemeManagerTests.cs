using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Common.UI;
using Xunit;

namespace Common.UI.Tests;

public sealed class ThemeManagerTests
{
    [Fact]
    public void Apply_null_throws()
    {
        RunSta(() => Assert.Throws<ArgumentNullException>(() => ThemeManager.Apply(null!)));
    }

    [Fact]
    public void Apply_merges_theme_values()
    {
        RunSta(() =>
        {
            var resources = new ResourceDictionary();
            ThemeManager.Apply(resources);
            var background = Assert.IsType<SolidColorBrush>(resources["App.Background"]);
            var foreground = Assert.IsType<SolidColorBrush>(resources["App.Foreground"]);
            Assert.Equal(Color.FromRgb(0xF3, 0xF0, 0xE8), background.Color);
            Assert.Equal(Color.FromRgb(0x1A, 0x1A, 0x1A), foreground.Color);
            Assert.Equal(16d, Assert.IsType<double>(resources["App.FontSize"]));
            Assert.Equal(10d, Assert.IsType<double>(resources["App.MarkupLabelFontSize"]));
            Assert.Equal(280d, Assert.IsType<double>(resources["App.FieldWidth"]));
            Assert.Equal(40d, Assert.IsType<double>(resources["App.NumericWidth"]));
            Assert.Equal(100d, Assert.IsType<double>(resources["App.FontFamilyWidth"]));
            Assert.Equal(24d, Assert.IsType<double>(resources["App.IconButtonSize"]));
            Assert.Equal(22d, Assert.IsType<double>(resources["App.PropertyControlHeight"]));
            Assert.Equal(22d, Assert.IsType<double>(resources["App.PropertyIconHeight"]));
            Assert.Equal(22d, Assert.IsType<double>(resources["App.NavIconSize"]));
            Assert.Equal(22d, Assert.IsType<double>(resources["App.NavControlHeight"]));
            Assert.Equal(32d, Assert.IsType<double>(resources["App.IconSize"]));
            Assert.Equal(new Thickness(1, 1, 1, 0), resources["App.MarkupIconBorder"]);
            Assert.Equal(new Thickness(1, 0, 1, 1), resources["App.MarkupLabelBorder"]);
            Assert.Equal(new Thickness(0, 2, 0, 2), resources["App.MarkupLabelPadding"]);
            Assert.Equal(new Thickness(0, 0, 6, 0), resources["App.PropertyLabelMargin"]);
            Assert.Equal(70d, Assert.IsType<double>(resources["App.AlignWidth"]));
            Assert.Equal(new Thickness(0, 0, 2, 0), resources["App.AlignButtonMargin"]);
            Assert.Equal(new Thickness(16), resources["App.Padding"]);
            Assert.Equal(new Thickness(0, 16, 0, 0), resources["App.SectionMargin"]);
            Assert.Equal(new Thickness(8, 0, 0, 0), resources["App.CloseButtonMargin"]);
            Assert.Equal(new Thickness(8, 4, 7, 4), resources["App.BarPadding"]);
            Assert.Equal(10d, Assert.IsType<double>(resources["App.CloseButtonGlyphSize"]));
            Assert.Equal(Color.FromRgb(0xE8, 0xE8, 0xE8), Assert.IsType<SolidColorBrush>(resources["App.CloseButtonBackground"]).Color);
            Assert.IsAssignableFrom<Geometry>(resources["App.CloseButtonGlyph"]);
            var separator = Assert.IsType<SolidColorBrush>(resources["App.PropertySeparatorBrush"]);
            Assert.Equal(Color.FromRgb(0x55, 0x55, 0x55), separator.Color);
            Assert.IsType<Style>(resources["PropertyBar.Separator"]);
            Assert.IsType<Style>(resources["PropertyBar.Label"]);
            Assert.IsType<Style>(resources["PropertyBar.Icon"]);
            Assert.IsType<Style>(resources["PropertyBar.IconButton"]);
            Assert.IsType<Style>(resources["PropertyBar.IconButtonSpaced"]);
            Assert.IsType<Style>(resources["PropertyBar.NumericBox"]);
            Assert.IsType<Style>(resources["PropertyBar.FillOpacityBox"]);
            Assert.IsType<Style>(resources["PropertyBar.ComboBox"]);
            Assert.IsType<Style>(resources["PropertyBar.FillGrid"]);
            Assert.IsType<Style>(resources["PropertyBar.InvertButton"]);
        });
    }

    private static readonly object PackGate = new();
    private static bool _packReady;

    internal static void EnsurePack()
    {
        lock (PackGate)
        {
            if (_packReady)
            {
                return;
            }

            Exception? failure = null;
            using var ready = new ManualResetEventSlim(false);
            var thread = new Thread(() =>
            {
                try
                {
                    var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                    ThemeManager.Apply(application.Resources);
                }
                catch (Exception ex)
                {
                    failure = ex;
                }

                ready.Set();
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();
            ready.Wait();
            if (failure is not null)
            {
                ExceptionDispatchInfo.Capture(failure).Throw();
            }

            _packReady = true;
        }
    }

    private static void RunSta(Action action)
    {
        EnsurePack();
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }
}
