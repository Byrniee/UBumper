using Avalonia;
using UBumper.Desktop.Views;

namespace UBumper.Desktop.Tests.Views;

public sealed class PopupPlacementTests
{
    private static readonly PixelRect Screen = new(0, 0, 1920, 1080);
    private static readonly PixelSize Popup = new(380, 200);

    [Fact]
    public void Calculate_PlacesBottomRight_WhenTheTaskBarIsAtTheBottom()
    {
        // Act
        PixelPoint point = PopupPlacement.Calculate(Screen, new PixelRect(0, 0, 1920, 1032), Popup, 1, isMacOS: false);

        // Assert
        Assert.Equal(new PixelPoint(1920 - 380 - 12, 1032 - 200 - 12), point);
    }

    [Fact]
    public void Calculate_PlacesTopRight_WhenOnMacOS()
    {
        // Act
        PixelPoint point = PopupPlacement.Calculate(Screen, new PixelRect(0, 25, 1920, 980), Popup, 1, isMacOS: true);

        // Assert
        Assert.Equal(new PixelPoint(1920 - 380 - 12, 25 + 12), point);
    }

    [Fact]
    public void Calculate_PlacesTopRight_WhenTheTaskBarIsAtTheTop()
    {
        // Act
        PixelPoint point = PopupPlacement.Calculate(Screen, new PixelRect(0, 48, 1920, 1032), Popup, 1, isMacOS: false);

        // Assert
        Assert.Equal(new PixelPoint(1920 - 380 - 12, 48 + 12), point);
    }

    [Fact]
    public void Calculate_PlacesBottomLeft_WhenTheTaskBarIsOnTheLeft()
    {
        // Act
        PixelPoint point = PopupPlacement.Calculate(Screen, new PixelRect(60, 0, 1860, 1080), Popup, 1, isMacOS: false);

        // Assert
        Assert.Equal(new PixelPoint(60 + 12, 1080 - 200 - 12), point);
    }

    [Fact]
    public void Calculate_ScalesTheMarginAndStaysOnTheSecondScreen_WhenTheScreenIsOffsetAndScaled()
    {
        // Arrange
        PixelRect bounds = new(1920, 0, 2560, 1440);
        PixelRect workingArea = new(1920, 0, 2560, 1380);

        // Act
        PixelPoint point = PopupPlacement.Calculate(bounds, workingArea, new PixelSize(570, 300), 1.5, isMacOS: false);

        // Assert
        Assert.Equal(new PixelPoint(1920 + 2560 - 570 - 18, 1380 - 300 - 18), point);
    }

    [Fact]
    public void Calculate_KeepsThePopupInside_WhenItIsLargerThanTheWorkingArea()
    {
        // Act
        PixelPoint point = PopupPlacement.Calculate(Screen, new PixelRect(0, 0, 1920, 1032), new PixelSize(4000, 2000), 1, isMacOS: false);

        // Assert
        Assert.Equal(new PixelPoint(0, 0), point);
    }
}
