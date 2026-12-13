namespace RetroMediaLab.Tests.Emulation.ControllerInput;
[Collection("WPF")]
public class ControllerInputTests(RetroMediaLab.Tests.Application.TestInfrastructure.StaExecutionScenarios sta)
{
    [Fact]
    public Task HostCharactersRespectGlobalShortcutsAndExplicitKeyboardAssignments() => sta.Run(() =>
    {
        var snapshots = new List<RetroMediaLab.Emulation.Contracts.EmulationInputSnapshot>();
        var physicalKeys = new HashSet<RetroMediaLab.Emulation.Enums.EmulationKey>();
        var bindings = new Dictionary<string, string> { ["D3"] = "D4" };
        var input = RetroMediaLab.Tests.Application.TestInfrastructure.ControlledDependencies.Simulate<RetroMediaLab.Emulation.Interfaces.IEmulationInput>((method, args) => method.Name switch
        {
            "get_KeyboardBindings" => bindings,
            "get_SupportsPointerCapture" or "get_CapturePointerOnClick" => false,
            "SetInput" => Record((RetroMediaLab.Emulation.Contracts.EmulationInputSnapshot)args[0]!),
            _ => throw new InvalidOperationException(method.Name)
        });
        object? Record(RetroMediaLab.Emulation.Contracts.EmulationInputSnapshot snapshot) { snapshots.Add(snapshot); return null; }
        var machine = RetroMediaLab.Tests.Application.TestInfrastructure.ControlledDependencies.Simulate<RetroMediaLab.Emulation.Interfaces.IEmulatedMachine>((method, _) => method.Name switch
        {
            "get_Input" => input,
            "get_State" => RetroMediaLab.Emulation.Enums.EmulationMachineState.Running,
            _ => throw new InvalidOperationException(method.Name)
        });
        var actions = 0;
        var shortcut = new RetroMediaLab.App.Contracts.Input.GlobalShortcutBinding("action", new(System.Windows.Input.ModifierKeys.None, [System.Windows.Input.Key.D3]));
        var view = new RetroMediaLab.App.Views.Controls.Emulation.Machine.MachineView();
        using var controller = new RetroMediaLab.App.Controllers.Emulation.Machine.MachineInputController(view, new System.Windows.Controls.Border(), IntPtr.Zero, () => machine, [shortcut], _ => { actions++; return Task.CompletedTask; }, () => true,
            readPhysicalInput: () => new(physicalKeys, new(0, 0, 0, false, false, false), []), focus: (_, _) => { }, automaticPolling: false);
        controller.SetPowered(true);
        physicalKeys.Add(RetroMediaLab.Emulation.Enums.EmulationKey.D3);
        controller.HandleKeyDown(System.Windows.Input.Key.D3, System.Windows.Input.ModifierKeys.None);
        controller.Publish();
        Assert.Equal(1, actions);
        Assert.DoesNotContain(RetroMediaLab.Emulation.Enums.EmulationKey.D3, snapshots[^1].Keys);
        Assert.Empty(snapshots[^1].HostCharacters!);
        physicalKeys.Clear();
        controller.HandleKeyUp(System.Windows.Input.Key.D3, System.Windows.Input.ModifierKeys.None);
        physicalKeys.Add(RetroMediaLab.Emulation.Enums.EmulationKey.D4);
        controller.HandleKeyDown(System.Windows.Input.Key.D4, System.Windows.Input.ModifierKeys.None);
        Assert.Contains(RetroMediaLab.Emulation.Enums.EmulationKey.D3, snapshots[^1].Keys);
        Assert.DoesNotContain(RetroMediaLab.Emulation.Enums.EmulationKey.D4, snapshots[^1].Keys);
        Assert.False(snapshots[^1].HostCharacters!.ContainsKey(RetroMediaLab.Emulation.Enums.EmulationKey.D3));
        physicalKeys.Clear();
        controller.HandleKeyUp(System.Windows.Input.Key.D4, System.Windows.Input.ModifierKeys.None);
        Assert.Empty(snapshots[^1].Keys);
    });
    [Fact] public void FallbackDeduplicationPreservesTwoIdenticalPhysicalPadsAndHandlesRemoval()=>DeviceClassificationScenarios.Duplicates();
    [Fact] public void InputMappingsResolveSelectedDeviceKeysAndAxisThresholds() => BindingsAndFeedbackScenarios.Mapping();
    [Theory] [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)]
    public void HidReportsNormalizeLengthIdsValuesAndBackendErrors(int variant) => AnalogAndHidScenarios.Report(variant);
    [Fact] public Task SessionInputRoutesRemappedKeysAndReleasesInactiveSession() => sta.Run(BindingsAndFeedbackScenarios.Routing);
    [Theory]
    [InlineData(0x045e,0x028e,"xbox-360",false)]
    [InlineData(0x045e,0x0b12,"xbox-series",false)]
    [InlineData(0x10f5,0x7122,"xbox-rematch-core",true)]
    [InlineData(0x0810,0xe501,"mega-drive-6-usb-replica",true)]
    [InlineData(0x0079,0x0006,"nintendo-64-usb-replica",true)]
    [InlineData(0x054c,0x05c4,"sony-dualshock-4",true)]
    [InlineData(0x054c,0x09cc,"sony-dualshock-4",true)]
    [InlineData(0x054c,0x0ce6,"sony-dualsense",true)]
    public void KnownControllerIdentity(ushort vendor, ushort product, string model, bool exact) => DeviceClassificationScenarios.Known(vendor,product,model,exact);
    [Theory]
    [InlineData(0x045e, 0x028e)]
    [InlineData(0x045e, 0x0b12)]
    [InlineData(0x10f5, 0x7122)]
    [InlineData(0x0810, 0xe501)]
    [InlineData(0x0079, 0x0006)]
    [InlineData(0x054c, 0x05c4)]
    [InlineData(0x054c, 0x09cc)]
    [InlineData(0x054c, 0x0ce6)]
    public void KnownPhysicalControllerName(ushort vendor, ushort product) => DeviceClassificationScenarios.KnownPhysicalName(vendor, product);
    [Fact] public void UnregisteredHardwareIsNotIdentified() => DeviceClassificationScenarios.UnknownHardware();
    [Fact] public void UnknownAndAmbiguousControllerNames() => DeviceClassificationScenarios.Fallbacks();
    [Theory] [InlineData(0x40000u,0,0,true)] [InlineData(0xeu,0,0,true)] [InlineData(1u,1,4,true)] [InlineData(1u,1,5,true)] [InlineData(1u,1,8,true)] [InlineData(1u,1,6,false)] [InlineData(1u,2,4,false)] [InlineData(0u,1,4,false)]
    public void ControllerClassificationUsesKindAndUsage(uint kind, ushort page, ushort usage, bool expected) => DeviceClassificationScenarios.Classification(kind,page,usage,expected);
    [Theory] [InlineData(255u, 8, true, -1)] [InlineData(128u, 8, true, -128)] [InlineData(127u, 8, true, 127)] [InlineData(255u, 8, false, 255)] [InlineData(65535u, 16, true, -1)] [InlineData(4294967295u, 32, true, -1)]
    public void HidSignedFields(uint raw, ushort bits, bool signed, int expected) => AnalogAndHidScenarios.Signed(raw,bits,signed,expected);
    [Theory] [InlineData(-100, -100, 100, 0f)] [InlineData(0, -100, 100, .5f)] [InlineData(100, -100, 100, 1f)] [InlineData(-200, -100, 100, 0f)] [InlineData(200, -100, 100, 1f)] [InlineData(3, 5, 5, 0f)] [InlineData(0, int.MinValue, int.MaxValue, .5f)]
    public void HidAxisNormalization(int raw, int minimum, int maximum, float expected) => AnalogAndHidScenarios.Normalize(raw,minimum,maximum,expected);
    [Fact] public void HatDirectionsAndNeutralValues() => AnalogAndHidScenarios.Hat();
    [Fact] public void AnalogDeadZonesClampAndRemoveTriggerButtons()=>AnalogAndHidScenarios.DeadZones();
    [Fact] public void PointerDeltasAccumulateOnceWithoutOverflow()=>BindingsAndFeedbackScenarios.Accumulate();
    [Fact] public void KeyboardChordMatchesExactlyAndIdentifiesReservedKeys()=>BindingsAndFeedbackScenarios.Chords();
}
