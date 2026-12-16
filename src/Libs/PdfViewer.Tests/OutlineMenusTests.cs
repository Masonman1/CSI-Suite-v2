using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class OutlineMenusTests
{
    [Fact]
    public void Close_stops_the_add_click()
    {
        RunSta(() =>
        {
            var added = false;
            var menus = new OutlineMenus(
                () => true,
                _ => added = true,
                _ => { },
                _ => { });
            var outline = new TreeView();
            var press = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Right)
            {
                RoutedEvent = UIElement.PreviewMouseRightButtonDownEvent,
                Source = outline
            };
            menus.OutlineOpening(outline, press, cropping: false);
            var item = Assert.IsType<MenuItem>(outline.ContextMenu!.Items[0]);
            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, item));
            Assert.True(added);

            added = false;
            menus.Close();
            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, item));
            Assert.False(added);
        });
    }

    private static void RunSta(Action action)
    {
        Common.UI.Tests.ThemeManagerTests.EnsurePack();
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
