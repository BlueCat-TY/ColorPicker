using System.Threading;
using System.Windows;
using System.Windows.Media;
using ColorPicker.App.Controls;
using ColorPicker.App.Models;

namespace ColorPicker.App.Tests;

public class ShadeRailTests
{
    [Fact]
    public void Cells_DrawFaintDividersAndFrameDrawsOuterBorder()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var rail = new ShadeRail();
                Assert.Equal(ColorState.ShadeCount, rail.Cells.Count);

                for (var index = 0; index < rail.Cells.Count; index++)
                {
                    var cell = rail.Cells[index];
                    if (index == rail.Cells.Count - 1)
                    {
                        Assert.Equal(new Thickness(0), cell.BorderThickness);
                        Assert.Same(Brushes.Transparent, cell.BorderBrush);
                        continue;
                    }

                    Assert.Equal(new Thickness(0, 0, 1, 0), cell.BorderThickness);
                    var brush = Assert.IsType<SolidColorBrush>(cell.BorderBrush);
                    Assert.InRange(brush.Color.A, 1, 64);
                    Assert.True(brush.IsFrozen);
                }

                Assert.Equal(new Thickness(1), rail.RailFrame.BorderThickness);
                var frameBrush = Assert.IsType<SolidColorBrush>(rail.RailFrame.BorderBrush);
                Assert.InRange(frameBrush.Color.A, 1, 128);
                Assert.True(frameBrush.IsFrozen);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(10)), "Shade rail verification timed out.");
        Assert.Null(failure);
    }
}
