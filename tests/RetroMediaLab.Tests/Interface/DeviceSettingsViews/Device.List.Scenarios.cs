using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.Infrastructure.Hardware.Input.Interfaces;
using RetroMediaLab.Infrastructure.Hardware.Input.Calibration;
using RetroMediaLab.Infrastructure.Hardware.Input.Contracts;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using RetroMediaLab.App.Localization.Extensions;
using RetroMediaLab.App.Views.Controls.Options;
using System.Windows;
namespace RetroMediaLab.Tests.Interface.DeviceSettingsViews;

internal static class DeviceListScenarios
{
    internal sealed class Source : IGameInputControllerSource
    {
        public IReadOnlyList<GameInputDeviceDescriptor> Devices = [Device("one"), Device("two")];
        public GameInputLiveState State = GameInputLiveState.Empty("one");
        public Action RefreshAction = () => { };
        public Exception? ReadError { get; set; }
        public int Started;
        public List<string> Reads = [];
        public List<(string Id, float Low, float High, float Left, float Right)> Rumbles = [];
        public Func<bool> RumbleResult = () => true;
        public void StartMonitoring() => Started++;
        public IReadOnlyList<GameInputDeviceDescriptor> GetConnectedDevices() => Devices;
        public void Refresh() => RefreshAction();
        public GameInputLiveState ReadState(string id) { Reads.Add(id); if (ReadError is { } error) throw error; return State with { DeviceId = id }; }
        public bool SetRumble(string id, float low, float high, float left, float right)
        { Rumbles.Add((id,low,high,left,right)); return RumbleResult(); }
    }
    internal sealed class Profiles : IPeripheralProfileStore
    {
        public Dictionary<string, PeripheralPresentationProfile>
            Visual = [];

        public Dictionary<string, ControllerAnalogDeadZoneProfile>
            Analog = [];

        public List<string> Saved = [];

        public IReadOnlyDictionary<string, string> GetModels()
            => Visual.ToDictionary(
                item => item.Key,
                item => item.Value.PeripheralId);

        public PeripheralPresentationProfile? GetVisual(
            string id)
            => Visual.GetValueOrDefault(id);

        public void SetVisual(
            string id,
            string peripheralId,
            string name)
        {
            Visual[id] = new(peripheralId, name);
            Saved.Add(id);
        }

        public void RemoveVisual(string id)
        {
            Visual.Remove(id);
            Saved.Add(id);
        }

        public ControllerAnalogDeadZoneProfile GetAnalog(
            string id)
            => Analog.GetValueOrDefault(
                id,
                ControllerAnalogDeadZoneProfile.Default);

        public void PreviewAnalog(
            string id,
            ControllerAnalogDeadZoneProfile profile)
        {
            Analog[id] = profile;
        }

        public void SaveAnalog(
            string id,
            ControllerAnalogDeadZoneProfile profile)
        {
            Analog[id] = profile;
            Saved.Add(id);
        }
    }
    internal static GameInputDeviceDescriptor Device(string id) => new(id,"device " + id,"synthetic","virtual-pnp",0xfffe,1,0,default,default,"root",Guid.Empty,default,default,GameInputKind.Gamepad,
        GameInputRumbleMotors.LowFrequency | GameInputRumbleMotors.HighFrequency | GameInputRumbleMotors.LeftTrigger | GameInputRumbleMotors.RightTrigger,
        default,"synthetic",[],[],new(default,0,0,false,false,true,false,false,false,false,0,new Dictionary<GameInputKind,IReadOnlyList<byte>>(),new Dictionary<GameInputKind,IReadOnlyList<byte>>()),[],[],[],false,"",[]);
    internal static OptionsControllersSection View(Source source, Profiles? profiles = null, List<Exception>? errors = null, Func<int,Task>? delay = null) =>
        new(source,(error,_) => { if(errors is null) Assert.Fail(error.ToString()); else errors.Add(error); },profiles ?? new Profiles(),delay ?? (_ => Task.CompletedTask));

    public static async Task Selection()
    {
        var source = new Source(); var profiles = new Profiles();
        var view = View(source,profiles); Assert.Equal(1,source.Started);
        await view.RefreshDevicesAsync(false);
        Assert.Equal(2,view.DeviceSelector.Items.Count); Assert.Equal("device one",view.ProductNameText.Text);
        Assert.Equal(Visibility.Visible,view.ModelSelectorPanel.Visibility);
        profiles.Visual["two"] = new(PeripheralHardwareIds.XboxSeries,"custom two");
        await view.RefreshDevicesAsync(true);
        view.DeviceSelector.SelectedIndex = 1; Assert.Equal("custom two",view.ProductNameText.Text);
        Assert.Same(source.Devices[1], Assert.IsType<ControllerDeviceChoice>(view.DeviceSelector.SelectedItem).Device);
        Assert.Equal("device two", source.Devices[1].ProductName);
        Assert.Equal("custom two", Assert.IsType<ControllerDeviceChoice>(view.DeviceSelector.SelectedItem).DisplayName);
        Assert.Equal(PeripheralHardwareIds.XboxSeries, view.Visualizer.PeripheralId);
        source.Devices = [Device("two"),Device("three") with { VendorId = 0x054c, ProductId = 0x05c4 }];
        await view.RefreshDevicesAsync(false);
        Assert.Equal("two",Assert.IsType<ControllerDeviceChoice>(view.DeviceSelector.SelectedItem).Device.Id);
        source.Devices = [source.Devices[1]]; await view.RefreshDevicesAsync(false);
        Assert.Equal("three",Assert.IsType<ControllerDeviceChoice>(view.DeviceSelector.SelectedItem).Device.Id);
        Assert.Equal(Visibility.Collapsed,view.ModelSelectorPanel.Visibility);
        source.Devices = []; await view.RefreshDevicesAsync(false);
        Assert.Empty(view.DeviceSelector.Items); Assert.Null(view.DeviceSelector.SelectedItem);
        Assert.Equal(LocExtension.Get("Controllers.NoneDetected"),view.ProductNameText.Text);
        Assert.False(view.LowFrequencyRumbleButton.IsEnabled); Assert.Equal(Visibility.Collapsed,view.RumblePanel.Visibility);
        Assert.Empty(profiles.Saved);
        var physical = Device("exact") with { VendorId = 0x054c, ProductId = 0x05c4 };
        source.Devices = [physical];
        profiles.Visual[physical.Id] = new(PeripheralHardwareIds.XboxSeries, "custom exact");
        await view.RefreshDevicesAsync(false);
        Assert.Equal(PeripheralHardwareIds.XboxSeries, view.Visualizer.PeripheralId);
        Assert.Equal("custom exact", view.ProductNameText.Text);
        Assert.Equal("custom exact", Assert.IsType<ControllerDeviceChoice>(view.DeviceSelector.SelectedItem).DisplayName);
        Assert.Equal(Visibility.Visible, view.ModelSelectorPanel.Visibility);
        view.ModelSelector.SelectedIndex = 0;
        Assert.Null(profiles.GetVisual(physical.Id));
        Assert.Equal(PeripheralHardwareIds.SonyDualShock4, view.Visualizer.PeripheralId);
        Assert.Equal(Visibility.Collapsed, view.ModelSelectorPanel.Visibility);
        Assert.Equal(physical.ProductName, view.ProductNameText.Text);
        Assert.Same(physical, Assert.IsType<ControllerDeviceChoice>(view.DeviceSelector.SelectedItem).Device);
    }
    public static async Task Failure()
    {
        var source = new Source(); var errors = new List<Exception>(); var view = View(source,errors:errors);
        await view.RefreshDevicesAsync(false); source.RefreshAction = () => throw new IOException("synthetic detection");
        await view.RefreshDevicesAsync(true);
        Assert.Empty(view.DeviceSelector.Items); Assert.Single(errors); Assert.True(view.DetectButton.IsEnabled);
        Assert.Equal(LocExtension.Get("Controllers.DetectionFailed"),view.DetectionStatus.Text);
        source.RefreshAction = () => { }; await view.RefreshDevicesAsync(true);
        Assert.Equal(2,view.DeviceSelector.Items.Count); Assert.Equal(LocExtension.Get("Controllers.DetectedCount",2),view.DetectionStatus.Text);
    }
}
