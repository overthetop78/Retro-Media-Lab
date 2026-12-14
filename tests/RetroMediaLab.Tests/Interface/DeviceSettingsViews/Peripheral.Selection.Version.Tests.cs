using System.Windows;
using RetroMediaLab.App.Views.Controls.Options;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Infrastructure.Hardware.Input.Interfaces;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using RetroMediaLab.Tests.Application.TestInfrastructure;

namespace RetroMediaLab.Tests.Interface.DeviceSettingsViews;

[Collection("WPF")]
public sealed class PeripheralSelectionVersionTests(StaExecutionScenarios sta)
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public Task ObsoleteReadCannotPublishStateOrError(bool changeModel, bool fail) => sta.RunAsync(async () =>
    {
        using var source = new BlockingSource { Fail = fail };
        var errors = new List<Exception>();
        var view = new OptionsControllersSection(source, (error, _) => errors.Add(error), new DeviceListScenarios.Profiles(), _ => Task.CompletedTask);
        Task? pending = null;
        try
        {
            await view.RefreshDevicesAsync(false);
            source.BlockNext = 1;
            pending = view.RefreshLiveStateAsync();
            await source.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            if (changeModel)
            {
                view.ModelSelector.SelectedItem = view.ModelSelector.Items.Cast<object>().Single(choice =>
                    (string?)choice.GetType().GetProperty("PeripheralId")!.GetValue(choice) == PeripheralHardwareIds.XboxOne);
                Assert.Equal(PeripheralHardwareIds.XboxOne, view.Visualizer.PeripheralId);
            }
            else
            {
                view.DeviceSelector.SelectedIndex = 1;
            }
            var status = view.DetectionStatus.Text;
            Assert.Null(view.PresentationLiveState);
            source.Release.Set();
            await pending;
            Assert.Null(view.PresentationLiveState);
            Assert.Equal(status, view.DetectionStatus.Text);
            Assert.Empty(errors);
            await view.RefreshLiveStateAsync();
            Assert.NotNull(view.PresentationLiveState);
        }
        finally
        {
            source.Release.Set();
            try { if (pending is not null) await pending; }
            finally { view.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent)); }
        }
    });

    private sealed class BlockingSource : IGameInputControllerSource, IDisposable
    {
        internal readonly TaskCompletionSource Entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal readonly ManualResetEventSlim Release = new(false);
        internal int BlockNext;
        internal bool Fail;
        public void StartMonitoring() { }
        public void Refresh() { }
        public IReadOnlyList<GameInputDeviceDescriptor> GetConnectedDevices() => [DeviceListScenarios.Device("one"), DeviceListScenarios.Device("two")];
        public GameInputLiveState ReadState(string id)
        {
            if (Interlocked.Exchange(ref BlockNext, 0) != 0)
            {
                Entered.TrySetResult();
                Release.Wait();
                if (Fail) throw new InvalidOperationException("obsolete read");
            }
            return GameInputLiveState.Empty(id);
        }
        public bool SetRumble(string id, float low, float high, float left, float right) => false;
        public void Dispose() => Release.Dispose();
    }
}
