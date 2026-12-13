using System.Xml.Linq;
using System.Windows;
using RetroMediaLab.App.Services.Input.ControllerVisualization;
using Xunit;

namespace RetroMediaLab.Tests.Interface.EmulationViews;

public sealed class PeripheralSvgGeometryTests
{
    [Fact]
    public void RectangleIsResolvedByElementId()
    {
        var document = XDocument.Parse(
            """
            <svg xmlns="http://www.w3.org/2000/svg">
                <rect id="button-a"
                      x="10" y="20"
                      width="30" height="40"/>
            </svg>
            """);

        var elements =
            PeripheralSvgGeometryReader.Read(document);

        var geometry =
            elements["button-a"].Geometry;

        Assert.Equal(
            new Rect(10, 20, 30, 40),
            geometry.Bounds);

        Assert.True(
            geometry.FillContains(
                new Point(20, 30)));

        Assert.False(
            geometry.FillContains(
                new Point(5, 5)));
    }

    [Fact]
    public void NestedTransformsAreApplied()
    {
        var document = XDocument.Parse(
            """
            <svg xmlns="http://www.w3.org/2000/svg">
                <g transform="translate(100 50)">
                    <g transform="scale(2)">
                        <rect id="button-a"
                              x="10" y="10"
                              width="20" height="20"/>
                    </g>
                </g>
            </svg>
            """);

        var elements =
            PeripheralSvgGeometryReader.Read(document);

        Assert.Equal(
            new Rect(120, 70, 40, 40),
            elements["button-a"].Geometry.Bounds);
    }

    [Fact]
    public void CircleUsesItsActualGeometry()
    {
        var document = XDocument.Parse(
            """
            <svg xmlns="http://www.w3.org/2000/svg">
                <circle id="button-a"
                        cx="50" cy="50" r="20"/>
            </svg>
            """);

        var elements =
            PeripheralSvgGeometryReader.Read(document);

        var geometry =
            elements["button-a"].Geometry;

        Assert.True(
            geometry.FillContains(
                new Point(50, 50)));

        Assert.False(
            geometry.FillContains(
                new Point(31, 31)));
    }

    [Fact]
    public void GroupIncludesItsChildren()
    {
        var document = XDocument.Parse(
            """
            <svg xmlns="http://www.w3.org/2000/svg">
                <g id="directional-pad">
                    <rect x="10" y="10"
                          width="20" height="40"/>
                    <rect x="30" y="20"
                          width="20" height="20"/>
                </g>
            </svg>
            """);

        var elements =
            PeripheralSvgGeometryReader.Read(document);

        Assert.Equal(
            new Rect(10, 10, 40, 40),

            elements["directional-pad"]
                .Geometry.Bounds);
    }

    [Fact]
    public void DefinitionsAreNotInteractive()
    {
        var document = XDocument.Parse(
            """
            <svg xmlns="http://www.w3.org/2000/svg">
                <defs>
                    <rect id="unused"
                          width="20" height="20"/>
                </defs>
                <rect id="button-a"
                      width="20" height="20"/>
            </svg>
            """);

        var elements =
            PeripheralSvgGeometryReader.Read(document);

        Assert.False(
            elements.ContainsKey("unused"));

        Assert.True(
            elements.ContainsKey("button-a"));
    }
}
