using System.Reflection;
using System.Windows;
using RetroMediaLab.App.ViewModels.Input;
using RetroMediaLab.Infrastructure.Hardware.Input.Contracts;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using RetroMediaLab.Tests.Application.TestInfrastructure;

namespace RetroMediaLab.Tests.Interface.DeviceSettingsViews;

[Collection("WPF")]
public sealed class PeripheralPreviewWithoutArtworkTests(StaExecutionScenarios sta)
{
    [Fact]
    public Task PhysicalTableStillUpdatesWithoutGraphicProjection() => sta.RunAsync(async () =>
    {
        var source = new DeviceListScenarios.Source();
        var view = DeviceListScenarios.View(source);
        try
        {
            await view.RefreshDevicesAsync(false);
            typeof(RetroMediaLab.App.Views.Controls.Options.OptionsControllersSection)
                .GetField("_physicalMapping", BindingFlags.Instance | BindingFlags.NonPublic)!
                .SetValue(view, new PeripheralPhysicalMapping("synthetic", "gameinput")
                {
                    Controls = [new("fire", "button:1")]
                });
            source.State = source.State with
            {
                Controls = [new(GameInputControlType.Button, 1, GameInputLabel.None, 1f)]
            };
            await view.RefreshLiveStateAsync();
            Assert.False(view.Visualizer.HasArtwork);
            Assert.Empty(view.Visualizer.SvgState.PhysicalValues);
            Assert.True(Assert.IsType<ControllerInputRow>(Assert.Single(view.ControlsGrid.Items.Cast<object>())).Active);
            Assert.Same(source.State.Controls, view.PresentationLiveState!.Controls);
        }
        finally
        {
            view.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
        }
    });
}
