using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.App.Views.Controls.Options;
using RetroMediaLab.Tests.Application.TestInfrastructure;
using System.Windows;

namespace RetroMediaLab.Tests.Interface.EmulationViews;

[Collection("WPF")]
public sealed class PeripheralSvgStatePublicationTests(StaExecutionScenarios sta)
{
    [Fact]
    public Task EqualValuesDoNotRepublishAndChangedValuesDo() => sta.Run(() =>
    {
        var visualizer = new ControllerVisualizer();
        var publications = 0;
        EventHandler changed = (_, _) => publications++;
        visualizer.PresentationChanged += changed;
        try
        {
            visualizer.SvgState = new PeripheralSvgState();
            Assert.Equal(0, publications);
            var first = new PeripheralSvgState { CommandValues = new Dictionary<string, float> { ["a"] = 1f } };
            visualizer.SvgState = first;
            visualizer.SvgState = new PeripheralSvgState { CommandValues = new Dictionary<string, float> { ["a"] = 1f } };
            Assert.Equal(1, publications);
            Assert.Same(first, visualizer.SvgState);
            visualizer.SvgState = new PeripheralSvgState { CommandValues = new Dictionary<string, float> { ["a"] = 0f } };
            Assert.Equal(2, publications);
        }
        finally
        {
            visualizer.PresentationChanged -= changed;
            visualizer.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
        }
    });
}
