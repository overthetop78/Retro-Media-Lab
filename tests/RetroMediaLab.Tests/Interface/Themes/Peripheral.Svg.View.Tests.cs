using System.Windows;
using System.Windows.Controls;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.App.Enums.Input.ControllerVisualization;
using RetroMediaLab.App.Views.Controls.Emulation.Input;
using RetroMediaLab.App.Views.Controls.Options;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Tests.Application.TestInfrastructure;

namespace RetroMediaLab.Tests.Interface.Themes;

[Collection("WPF")]
public sealed class PeripheralSvgViewTests(StaExecutionScenarios sta)
{
    [Theory]
    [InlineData("Orbit")]
    [InlineData("Windows95")]
    [InlineData("WindowsXP")]
    public Task RenamedViewSynchronizesAndDetachesWithoutOwningItsSource(string theme) => sta.Run(() =>
    {
        var source = new ControllerVisualizer
        {
            Mode = PeripheralVisualizationMode.Emulated,
            PeripheralId = PeripheralHardwareIds.MegaDrive6,
            ControlBindings = [new("a", "action")],
            BitmapCommands = new Dictionary<RetroMediaLab.Emulation.Enums.EmulationControllerVisualControl, string> { [RetroMediaLab.Emulation.Enums.EmulationControllerVisualControl.FaceA] = "action" },
            BitmapPhysicalBindings = new Dictionary<RetroMediaLab.Emulation.Enums.EmulationControllerVisualControl, RetroMediaLab.Emulation.Contracts.PeripheralControlBinding> { [RetroMediaLab.Emulation.Enums.EmulationControllerVisualControl.FaceA] = new("physical-a", "a") }
        };
        var editor = new InputBindingEditor();
        editor.SetRows([new RetroMediaLab.Emulation.Contracts.InputBindingDefinition("action", "Common.Save", "")], new Dictionary<string, string>());
        UserControl? view = null;
        try
        {
            view = theme switch
            {
                "Orbit" => new RetroMediaLab.App.Theme.Orbit.Views.PeripheralArtworkView(source, editor),
                "Windows95" => new RetroMediaLab.App.Theme.OS.Editions.Windows95.Views.PeripheralArtworkView(source, editor),
                "WindowsXP" => new RetroMediaLab.App.Theme.OS.Editions.WindowsXP.Views.PeripheralArtworkView(source, editor),
                _ => throw new ArgumentOutOfRangeException(nameof(theme))
            };
            var drawing = Assert.IsType<ControllerVisualizer>(view.Content);
            Assert.Equal(source.Mode, drawing.Mode);
            Assert.Equal(source.PeripheralId, drawing.PeripheralId);
            Assert.Same(source.ControlBindings, drawing.ControlBindings);
            Assert.Same(source.BitmapCommands, drawing.BitmapCommands);
            Assert.Same(source.BitmapPhysicalBindings, drawing.BitmapPhysicalBindings);
            var clicked = (Action<string>)typeof(ControllerVisualizer)
                .GetField("CommandClicked", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .GetValue(drawing)!;
            clicked("action");
            Assert.Same(Assert.Single(editor.Rows), Assert.IsType<ListBox>(editor.FindName("BindingsList")).SelectedItem);
            Assert.False(editor.CaptureKeyboardKeyDown(System.Windows.Input.Key.F8, System.Windows.Input.ModifierKeys.None));
            var active = new PeripheralSvgState { CommandValues = new Dictionary<string, float> { ["action"] = 1f } };
            source.SvgState = active;
            // The common preview controller clears non-monitorable, unloaded SVG views.
            Assert.False(drawing.HasArtwork);
            Assert.Empty(drawing.SvgState.CommandValues);
            Assert.Same(active, source.SvgState);
            ((IDisposable)view).Dispose();
            Assert.Null(view.Content);
            Assert.Same(active, source.SvgState);
            Assert.Null(drawing.PeripheralId);
            Assert.Null(drawing.BitmapPhysicalBindings);
            source.SvgState = PeripheralSvgState.Empty;
            source.PeripheralId = PeripheralHardwareIds.MegaDrive3;
            Assert.Null(drawing.PeripheralId);
            Assert.Null(drawing.BitmapPhysicalBindings);
        }
        finally
        {
            try { (view as IDisposable)?.Dispose(); }
            finally
            {
                source.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
                editor.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
            }
        }
    });
}
