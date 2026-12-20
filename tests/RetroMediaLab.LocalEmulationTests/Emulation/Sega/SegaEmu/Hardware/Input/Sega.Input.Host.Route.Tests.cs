using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using System.Reflection;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Contracts;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Enums;
using RetroMediaLab.Emulation.Sega.Emulators.Common.Interop.Functions;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Factories;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using SnapshotMapper = RetroMediaLab.Emulation.Sega.Common.Machines.Common.Functions.InputSnapshotFunctions;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Functions;

namespace RetroMediaLab.Tests.Emulation.Sega.SegaEmu.Hardware.Input;

[Collection("Dreamcast boot")]
public sealed partial class SegaInputHostRouteTests
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    [Fact]
    public void Sc3000BasicSaveStateIsExposedThroughTheSdkWhileTapeRemainsUnsupported()
    {
        WithCore(CoreSettingsFunctions.Configure(new("Sc3000", "segaemu")), (core, board) =>
        {
            var computer = Assert.IsType<RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sc3000.Sc3000Machine>(board);
            computer.GetType().GetField("_basicCartridge", Private)!.SetValue(computer, new byte[0x8000]);
            Assert.True(computer.HasBasicCartridge);
            Assert.True(core.SupportsSaveStates);
            var ram = (byte[])global::RetroMediaLab.Tests.Emulation.Sega.SegaEmu.SegaBoardTestAccess.ImplementationType(board).GetField("work_ram", Private)!.GetValue(board)!;
            ram[0x8123] = 0x5a;
            byte[] state = core.SaveState();
            ram[0x8123] = 0;
            core.LoadState(state);
            Assert.Equal(0x5a, ram[0x8123]);
            typeof(ManagedCore).GetField("_sc3000Tape", Private)!.SetValue(core, new EmulationTapeSignal(ReadOnlyMemory<short>.Empty, 44100));
            Assert.False(core.SupportsSaveStates);
            Assert.Throws<NotSupportedException>(() => core.SaveState());
        });
    }

    [Theory]
    [InlineData("B", 0x0004u)]
    [InlineData("A", 0x0002u)]
    [InlineData("L", 0x0001u)]
    [InlineData("Y", 0x0400u)]
    [InlineData("X", 0x0200u)]
    [InlineData("R", 0x0100u)]
    [InlineData("Start", 0x0008u)]
    public void DreamcastArcadeStickExposesAllSixButtonsAndSendsTheirActualMapleBits(string command, uint expected)
    {
        var configuration = CoreSettingsFunctions.Configure(new("Dreamcast", "segaemu", Input: new(Controllers:
            [new(0, PeripheralCategory.SegaDreamcastArcadeStick,
                Mappings: new Dictionary<string, string> { [command] = "Keyboard:Z" })])));
        Assert.Contains(InputSettingsFunctions.Describe(configuration).ControllerPorts[0].Bindings.Definitions,
            definition => definition.Id == command);
        var core = new ManagedCore();
        try
        {
            typeof(ManagedCore).GetField("_configuration", Private)!.SetValue(core, configuration);
            core.SetInput(SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Keys = new HashSet<EmulationKey> { EmulationKey.Z } }, configuration));
            typeof(ManagedCore).GetMethod("PollDreamcastInput", Private)!.Invoke(core, null);
            byte[] packet = new byte[12];
            RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.DreamcastMapleController.ReplyAsciiStick(
                0, RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol.MDCF_GetCondition, packet, out int length);
            Assert.Equal(packet.Length, length);
            Assert.Equal(unchecked((ushort)~expected), System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(4)));
        }
        finally { core.Dispose(); }
    }

    [Fact]
    public void DreamcastLiveDeviceChangeUsesMapleWithoutAnEightBitBoard()
    {
        var configuration = CoreSettingsFunctions.Configure(new("Dreamcast", "segaemu", Input: new(Controllers:
            [new(0, PeripheralCategory.SegaDreamcastController), new(1, PeripheralCategory.SegaDreamcastMouse)])));
        var previous = (RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDeviceType[])RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleSettings.MainDevices.Clone();
        var expansions = (RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDeviceType[,])RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleSettings.ExpansionDevices.Clone();
        var context = DreamcastBoard.Instance.Sh4.Runtime.Context;
        nuint previousAddress = context.NativeAddress;
        nint buffer = 0;
        var core = new ManagedCore();
        try
        {
            int size = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ContextLayout.Size;
            buffer = System.Runtime.InteropServices.Marshal.AllocHGlobal(size);
            System.Runtime.InteropServices.Marshal.Copy(new byte[size], 0, buffer, size);
            context.BindNativeAddress((nuint)buffer);
            typeof(ManagedCore).GetField("_configuration", Private)!.SetValue(core, configuration);
            typeof(ManagedCore).GetMethod("ConfigureDreamcastPorts", Private)!.Invoke(core, null);
            core.SetControllerPortDevice(0, PeripheralCategory.SegaDreamcastKeyboard);
            Assert.Equal(RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDeviceType.Keyboard,
                RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleSettings.MainDevices[0]);
            Assert.Equal(RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDeviceType.Mouse,
                RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleSettings.MainDevices[1]);
            core.SetControllerPortDevice(0, PeripheralCategory.None);
            Assert.Equal(RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDeviceType.None,
                RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleSettings.MainDevices[0]);
        }
        finally
        {
            try { core.Dispose(); }
            finally
            {
                try
                {
                    previous.CopyTo(RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleSettings.MainDevices, 0);
                    Array.Copy(expansions, RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleSettings.ExpansionDevices, expansions.Length);
                    RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleInterface.Reset(false);
                }
                finally
                {
                    context.BindNativeAddress(previousAddress);
                    if (buffer != 0) System.Runtime.InteropServices.Marshal.FreeHGlobal(buffer);
                }
            }
        }
    }

    [Fact]
    public void DreamcastKeyboardAndMouseExposeAndApplyTheMiddleButtonBindingTogether()
    {
        var configuration = CoreSettingsFunctions.Configure(new("Dreamcast", "segaemu", Input: new(Controllers:
            [new(0, PeripheralCategory.SegaDreamcastKeyboard), new(1, PeripheralCategory.SegaDreamcastMouse)])));
        var settings = InputSettingsFunctions.Describe(configuration);
        Assert.NotNull(settings.Keyboard);
        Assert.Null(settings.Mouse);
        var mousePort = settings.ControllerPorts[1];
        Assert.Contains(mousePort.Bindings.Definitions, definition => definition.Id == "MegaMouse.Middle");
        settings = settings with { ControllerPorts = settings.ControllerPorts.Select(port => port.Number == mousePort.Number
            ? port with { Bindings = port.Bindings with { Values = new Dictionary<string, string> { ["MegaMouse.Middle"] = "Keyboard:Space" } } } : port).ToArray() };
        configuration = InputSettingsFunctions.Apply(configuration, settings);
        var mapped = SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
            { Keys = new HashSet<EmulationKey> { EmulationKey.Space } }, configuration);
        Assert.True(mapped.Controllers[1].Pointer!.Middle);
    }

    [Theory]
    [InlineData(0, 0, 319, 239)]
    [InlineData(-32767, 0, 0, 239)]
    [InlineData(32767, 0, 639, 239)]
    [InlineData(0, -32767, 319, 0)]
    [InlineData(0, 32767, 319, 479)]
    public void DreamcastGunAimingUsesSdkKeyboardAndHostAxes(short x, short y, int expectedX, int expectedY)
    {
        foreach (bool keyboard in new[] { false, true })
        {
            var mappings = new Dictionary<string, string>();
            foreach (string direction in new[] { "Left", "Right", "Up", "Down" })
                mappings["LeftStick" + direction] = keyboard ? "Keyboard:" + direction : "Controller:LeftStick" + direction;
            var configuration = CoreSettingsFunctions.Configure(new("Dreamcast", "segaemu", Input: new(Controllers:
                [new(0, PeripheralCategory.SegaDreamcastLightGun, Mappings: mappings)])));
            Assert.Contains(InputSettingsFunctions.Describe(configuration).ControllerPorts[0].Bindings.Definitions,
                definition => definition.Id == "LeftStickRight");
            var keys = new HashSet<EmulationKey>();
            if (keyboard && x != 0) keys.Add(x < 0 ? EmulationKey.Left : EmulationKey.Right);
            if (keyboard && y != 0) keys.Add(y < 0 ? EmulationKey.Up : EmulationKey.Down);
            var core = new ManagedCore();
            try
            {
                typeof(ManagedCore).GetField("_configuration", Private)!.SetValue(core, configuration);
                core.SetInput(SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                {
                    Keys = keys,
                    Controllers = [EmulationControllerState.Empty with { LeftX = x, LeftY = y }]
                }, configuration));
                typeof(ManagedCore).GetMethod("PollDreamcastInput", Private)!.Invoke(core, null);
                var (actualX, actualY, _) = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleMachine.ReadAbsolutePointer(0);
                Assert.Equal(expectedX, actualX);
                Assert.Equal(expectedY, actualY);
            }
            finally { core.Dispose(); }
        }
    }

    [Fact]
    public void DreamcastGunMouseMotionPersistsAndReloadProducesAnOffscreenShot()
    {
        var configuration = CoreSettingsFunctions.Configure(new("Dreamcast", "segaemu", Input: new(Controllers:
            [new(0, PeripheralCategory.SegaDreamcastLightGun, Mappings: new Dictionary<string, string>
                { ["B"] = "Mouse:Left", ["Select"] = "Mouse:Right", ["LeftStickRight"] = "Mouse:MoveRight", ["LeftStickLeft"] = "Mouse:MoveLeft",
                  ["LeftStickDown"] = "Mouse:MoveDown", ["LeftStickUp"] = "Mouse:MoveUp" })])));
        var projection = new SegaInputProjection();
        var core = new ManagedCore();
        try
        {
            typeof(ManagedCore).GetField("_configuration", Private)!.SetValue(core, configuration);
            void Poll(EmulationPointerState pointer)
            {
                core.SetInput(projection.MapInput(EmulationInputSnapshot.Empty with { Pointer = pointer }, configuration));
                typeof(ManagedCore).GetMethod("PollDreamcastInput", Private)!.Invoke(core, null);
            }
            Poll(new(100, -50, 0, true, false, false));
            var first = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleMachine.ReadAbsolutePointer(0);
            Assert.InRange(first.X, 320, 639);
            Assert.InRange(first.Y, 0, 238);
            Assert.Equal(0u, RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleMachine.ReadControllerInput(0).Keys & 4);
            Poll(new(0, 0, 0, false, true, false));
            var held = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleMachine.ReadAbsolutePointer(0);
            Assert.Equal(first.X, held.X);
            Assert.Equal(first.Y, held.Y);
            Assert.Equal(0u, RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleMachine.ReadControllerInput(0).Keys & 0x10000);
            byte[] packet = new byte[12];
            RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.DreamcastMapleLightGun.Reply(
                0, RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol.MDCF_GetCondition, packet, out int length);
            Assert.Equal(packet.Length, length);
            Assert.Equal(0, System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(4)) & 4);
        }
        finally { core.Dispose(); }
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 128)]
    [InlineData(1, 255)]
    public void DreamcastFishingThirdAccelerationReachesItsOwnMapleAxis(int direction, byte expected)
    {
        foreach (bool keyboard in new[] { false, true })
        {
            string command = direction < 0 ? SegaInputCommandIds.FishingZNegative : SegaInputCommandIds.FishingZPositive;
            var configuration = CoreSettingsFunctions.Configure(new("Dreamcast", "segaemu", Input: new(Controllers:
                [new(0, PeripheralCategory.SegaDreamcastFishingController, Mappings: new Dictionary<string, string>
                    { [command] = keyboard ? "Keyboard:Z" : "Controller:LeftTrigger" })])));
            Assert.Contains(InputSettingsFunctions.Describe(configuration).ControllerPorts[0].Bindings.Definitions,
                definition => definition.Id == command);
            var core = new ManagedCore();
            try
            {
                typeof(ManagedCore).GetField("_configuration", Private)!.SetValue(core, configuration);
                core.SetInput(SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                {
                    Keys = keyboard && direction != 0 ? new HashSet<EmulationKey> { EmulationKey.Z } : new HashSet<EmulationKey>(),
                    Controllers = [EmulationControllerState.Empty with
                        { LeftTrigger = !keyboard && direction != 0 ? short.MaxValue : (short)0 }]
                }, configuration));
                typeof(ManagedCore).GetMethod("PollDreamcastInput", Private)!.Invoke(core, null);
                byte[] packet = new byte[12];
                new RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.DreamcastMapleFishingController().Reply(
                    0, RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol.MDCF_GetCondition, packet, out int length);
                Assert.Equal(packet.Length, length);
                Assert.Equal(expected, packet[7]);
                Assert.All(packet[8..], value => Assert.Equal(128, value));
            }
            finally { core.Dispose(); }
        }
    }

    [Theory]
    [InlineData("B", 0x0004u)]
    [InlineData("A", 0x0002u)]
    [InlineData("X", 0x0001u)]
    [InlineData("L", 0x0800u)]
    [InlineData("R", 0x0100u)]
    [InlineData("Start", 0x0008u)]
    public void DreamcastMaracasSpecificButtonsReachTheMaplePacket(string command, uint expected)
    {
        var configuration = CoreSettingsFunctions.Configure(new("Dreamcast", "segaemu", Input: new(Controllers:
            [new(0, PeripheralCategory.SegaDreamcastMaracas,
                Mappings: new Dictionary<string, string> { [command] = "Keyboard:Z" })])));
        Assert.Contains(InputSettingsFunctions.Describe(configuration).ControllerPorts[0].Bindings.Definitions,
            definition => definition.Id == command);
        var core = new ManagedCore();
        try
        {
            typeof(ManagedCore).GetField("_configuration", Private)!.SetValue(core, configuration);
            core.SetInput(SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Keys = new HashSet<EmulationKey> { EmulationKey.Z } }, configuration));
            typeof(ManagedCore).GetMethod("PollDreamcastInput", Private)!.Invoke(core, null);
            byte[] packet = new byte[12];
            RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.DreamcastMapleController.ReplyMaracas(
                0, RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol.MDCF_GetCondition, packet, out int length);
            Assert.Equal(packet.Length, length);
            Assert.Equal(unchecked((ushort)~expected), System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(4)));
        }
        finally { core.Dispose(); }
    }

    [Theory]
    [InlineData("B", 0x0004u)]
    [InlineData("A", 0x0002u)]
    [InlineData("Y", 0x0400u)]
    [InlineData("X", 0x0200u)]
    [InlineData("Select", 0x0800u)]
    [InlineData("Start", 0x0008u)]
    public void DreamcastTwinStickButtonsAreExposedAndReachMaple(string command, uint expected)
    {
        var configuration = CoreSettingsFunctions.Configure(new("Dreamcast", "segaemu", Input: new(Controllers:
            [new(0, PeripheralCategory.SegaDreamcastTwinStick,
                Mappings: new Dictionary<string, string> { [command] = "Keyboard:Z" })])));
        Assert.Contains(InputSettingsFunctions.Describe(configuration).ControllerPorts[0].Bindings.Definitions,
            definition => definition.Id == command);
        var core = new ManagedCore();
        try
        {
            typeof(ManagedCore).GetField("_configuration", Private)!.SetValue(core, configuration);
            core.SetInput(SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Keys = new HashSet<EmulationKey> { EmulationKey.Z } }, configuration));
            typeof(ManagedCore).GetMethod("PollDreamcastInput", Private)!.Invoke(core, null);
            var (keys, _, _, _, _) = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleMachine.ReadControllerInput(0);
            Assert.Equal(expected, ~keys);
        }
        finally { core.Dispose(); }
    }

    [Theory]
    [InlineData("LeftStickLeft", -32767, 0, 0, 0, 0x0040u)]
    [InlineData("LeftStickRight", 32767, 0, 0, 0, 0x0080u)]
    [InlineData("LeftStickUp", 0, -32767, 0, 0, 0x0010u)]
    [InlineData("LeftStickDown", 0, 32767, 0, 0, 0x0020u)]
    [InlineData("RightStickLeft", 0, 0, -32767, 0, 0x4000u)]
    [InlineData("RightStickRight", 0, 0, 32767, 0, 0x8000u)]
    [InlineData("RightStickUp", 0, 0, 0, -32767, 0x1000u)]
    [InlineData("RightStickDown", 0, 0, 0, 32767, 0x2000u)]
    public void DreamcastTwinStickRoutesEachLeverFromKeyboardAndHostAxes(string command,
        short x, short y, short secondX, short secondY, uint expected)
    {
        foreach (bool keyboard in new[] { false, true })
        {
            var configuration = CoreSettingsFunctions.Configure(new("Dreamcast", "segaemu", Input: new(Controllers:
            [new(0, PeripheralCategory.SegaDreamcastTwinStick,
                Mappings: new Dictionary<string, string> { [command] = keyboard ? "Keyboard:Z" : "Controller:" + command }),
                new(1, PeripheralCategory.None), new(2, PeripheralCategory.None), new(3, PeripheralCategory.None)])));
            Assert.Contains(InputSettingsFunctions.Describe(configuration).ControllerPorts[0].Bindings.Definitions,
                definition => definition.Id == command);
            var core = new ManagedCore();
            try
            {
                typeof(ManagedCore).GetField("_configuration", Private)!.SetValue(core, configuration);
                core.SetInput(SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                {
                    Keys = keyboard ? new HashSet<EmulationKey> { EmulationKey.Z } : new HashSet<EmulationKey>(),
                    Controllers = [EmulationControllerState.Empty with
                        { LeftX = x, LeftY = y, RightX = secondX, RightY = secondY }]
                }, configuration));
                typeof(ManagedCore).GetMethod("PollDreamcastInput", Private)!.Invoke(core, null);
                var (keys, _, _, _, _) = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleMachine.ReadControllerInput(0);
                const uint directions = 0xf0f0;
                Assert.Equal(expected, ~keys & directions);
            }
            finally { core.Dispose(); }
        }
    }

    [Theory]
    [InlineData(PeripheralCategory.SegaSaturnController, 0x02)]
    [InlineData(PeripheralCategory.SegaSaturnVirtuaStick, 0x02)]
    [InlineData(PeripheralCategory.SegaSaturnTwinStick, 0x02)]
    [InlineData(PeripheralCategory.SegaSaturnThreeDControlPad, 0x16)]
    [InlineData(PeripheralCategory.SegaSaturnArcadeRacer, 0x13)]
    [InlineData(PeripheralCategory.SegaSaturnMissionStick, 0x15)]
    [InlineData(PeripheralCategory.SegaSaturnShuttleMouse, 0xE3)]
    [InlineData(PeripheralCategory.SegaSaturnVirtuaGun, 0x25)]
    public void SaturnCreatesHardwareSelectedBySdkBindings(PeripheralCategory type, int expectedId)
    {
        var configuration = CoreSettingsFunctions.Configure(new("Saturn", "segaemu",
            Controllers: [PeripheralCategory.SegaSaturnController, PeripheralCategory.SegaSaturnController],
            Input: new(Controllers: [new(0, type), new(1, PeripheralCategory.None)])));
        var core = new ManagedCore();
        try
        {
            typeof(ManagedCore).GetField("_configuration", Private)!.SetValue(core, configuration);
            typeof(ManagedCore).GetMethod("InitializeSaturnControllers", Private)!.Invoke(core, null);
            var devices = (Memory<byte>?[])typeof(ManagedCore).GetField("_saturnDevices", Private)!.GetValue(core)!;
            Assert.True(devices[0].HasValue);
            Assert.Equal(expectedId, devices[0]!.Value.Span[0]);
            Assert.Null(devices[1]);
        }
        finally { core.Dispose(); }
    }

    [Fact]
    public void PicoIntegratedControlsAreDescribedAndKeepTheirStylusAxes()
    {
        var configuration = CoreSettingsFunctions.Configure(new("Pico", "segaemu"));
        Assert.Equal(0, SegaInputTopology.ControllerModel(configuration with { EmulatorId = "gens" }).ControllerPortCount);
        var settings = InputSettingsFunctions.Describe(configuration);
        var port = Assert.Single(settings.ControllerPorts);
        Assert.Equal("Pico", port.DisplayName);
        Assert.Equal(nameof(PeripheralCategory.SegaPico), port.SelectedControllerId);
        Assert.Contains(port.Bindings.Definitions, definition => definition.Id == "Pico.X.Positive");
        Assert.Contains(port.Bindings.Definitions, definition => definition.Id == "Pico.Y.Negative");
        settings = settings with { ControllerPorts = [port with { Bindings = port.Bindings with
        {
            Values = new Dictionary<string, string>
            {
                ["Pico.X.Positive"] = "Keyboard:A", ["Pico.X.Negative"] = "Keyboard:B",
                ["Pico.Y.Positive"] = "Keyboard:C", ["Pico.Y.Negative"] = "Keyboard:D"
            }
        } }] };
        configuration = InputSettingsFunctions.Apply(configuration, settings);
        Assert.Equal(PeripheralCategory.SegaPico, configuration.Input!.Controllers![0].Peripheral);
        WithCore(configuration, (core, board) =>
        {
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Keys = new HashSet<EmulationKey> { EmulationKey.A, EmulationKey.D } }, configuration));
            Assert.Equal(380, board.Input.AnalogInputs[0]);
            Assert.Equal(508, board.Input.AnalogInputs[1]);
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Keys = new HashSet<EmulationKey> { EmulationKey.B, EmulationKey.C } }, configuration));
            Assert.Equal(60, board.Input.AnalogInputs[0]);
            Assert.Equal(759, board.Input.AnalogInputs[1]);
        });
    }

    [Theory]
    [InlineData(ModelConstants.MasterSystemConverterI)]
    [InlineData(ModelConstants.MasterSystemConverterII)]
    public void ConverterUsesMasterSystemPeripheralsAndItsOwnPauseButton(string converter)
    {
        var configuration = CoreSettingsFunctions.Configure(new("MegaDrive", "segaemu",
            Options: new Dictionary<string, string> { [SettingsConstants.MasterSystemConverter] = converter },
            Input: new(Controllers: [new(0, PeripheralCategory.SegaMasterSystemController,
                Mappings: new Dictionary<string, string> { ["ConsolePause"] = "Keyboard:P" })])));
        var input = InputSettingsFunctions.Describe(configuration);
        Assert.Contains(input.ControllerPorts[0].ControllerChoices, choice => choice.Id == nameof(PeripheralCategory.SegaPaddleControl));
        Assert.DoesNotContain(input.ControllerPorts[0].ControllerChoices, choice => choice.Id == nameof(PeripheralCategory.SegaTeamPlayer));
        Assert.Contains(input.ControllerPorts[0].Bindings.Definitions, definition => definition.Id == "ConsolePause");
        Assert.Equal(PeripheralCategory.SegaMasterSystemController,
            RetroMediaLab.Emulation.Sega.Common.Functions.ControllerFunctions.FromCommon(EmulationPeripheralCategory.RetroPad, configuration, 0));
        configuration = InputSettingsFunctions.Apply(configuration, input);
        Assert.Equal(PeripheralCategory.SegaMasterSystemController, configuration.Input!.Controllers![0].Peripheral);
        WithCore(configuration, (core, board) =>
        {
            Assert.True(board.Load("converter.sms", MachineIntegrationTests.Program(0x20)));
            board.RefreshConfiguration();
            Assert.Equal(RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants.SystemHardware.PowerBaseConverter, board.Hardware);
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Keys = new HashSet<EmulationKey> { EmulationKey.P } }, configuration));
            Assert.True((bool)global::RetroMediaLab.Tests.Emulation.Sega.SegaEmu.SegaBoardTestAccess.ImplementationType(board).GetProperty("PauseInterruptPressed", Private)!.GetValue(board)!);
            Assert.False((bool)global::RetroMediaLab.Tests.Emulation.Sega.SegaEmu.SegaBoardTestAccess.ImplementationType(board).GetProperty("ConsoleResetPressed", Private)!.GetValue(board)!);
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty, configuration));
            Assert.False((bool)global::RetroMediaLab.Tests.Emulation.Sega.SegaEmu.SegaBoardTestAccess.ImplementationType(board).GetProperty("PauseInterruptPressed", Private)!.GetValue(board)!);
        });
    }

    [Fact]
    public void JCartIsConfiguredFromCartridgeStorageBeforeAnyMediaIsLoaded()
    {
        var configuration = CoreSettingsFunctions.Configure(new("MegaDrive", "segaemu"));
        Assert.Equal(2, InputSettingsFunctions.Describe(configuration).ControllerPorts.Count);
        var storage = StorageSettingsFunctions.Describe(configuration);
        var device = Assert.Single(storage.AvailableDevices, item => item.Slot == EmulationMediaSlot.Cartridge0);
        Assert.Equal(StorageSettingsFunctionsConstants.JCartResource, device.ConfigurationOptionResourceKey);
        var original = Assert.Single(storage.DeviceSettings!, item => item.Slot == EmulationMediaSlot.Cartridge0);
        Assert.False(original.Cartridge!.OptionEnabled);
        var enabled = storage with { DeviceSettings = [original with { Cartridge = original.Cartridge with { OptionEnabled = true } }] };
        configuration = StorageSettingsFunctions.Apply(configuration, enabled);
        Assert.True(SegaInputTopology.JCartEnabled(configuration));
        var input = InputSettingsFunctions.Describe(configuration);
        Assert.Equal(4, input.ControllerPorts.Count);
        Assert.Equal(new[] { "J-Cart 1", "J-Cart 2" }, input.ControllerPorts.Skip(2).Select(port => port.DisplayName));
        configuration = InputSettingsFunctions.Apply(configuration, input);
        Assert.True(Assert.Single(StorageSettingsFunctions.Describe(configuration).DeviceSettings!,
            item => item.Slot == EmulationMediaSlot.Cartridge0).Cartridge!.OptionEnabled);
        configuration = StorageSettingsFunctions.Apply(configuration, storage);
        Assert.False(SegaInputTopology.JCartEnabled(configuration));
        Assert.Equal(2, InputSettingsFunctions.Describe(configuration).ControllerPorts.Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EmptyConsoleAndJCartSocketsDoNotShiftTheRemainingBindings(bool disconnectFirstJCart)
    {
        var configuration = CoreSettingsFunctions.Configure(new("MegaDrive", "segaemu",
            Options: new Dictionary<string, string> { [StorageSettingsFunctionsConstants.JCartEnabledOption] = bool.TrueString },
            Input: new(Controllers:
            [new(0, PeripheralCategory.SegaMegaDriveThreeButton), new(1, PeripheralCategory.None),
             new(10, disconnectFirstJCart ? PeripheralCategory.None : PeripheralCategory.SegaMegaDriveThreeButton),
             new(11, PeripheralCategory.SegaMegaDriveSixButton, Mappings: new Dictionary<string, string> { ["Y"] = "Keyboard:B" })])));
        configuration = InputSettingsFunctions.Apply(configuration, InputSettingsFunctions.Describe(configuration));
        WithCore(configuration, (core, board) =>
        {
            board.Input.Initialize(0x80, new(AutomaticPadType: 0, AdditionalPads: true));
            board.Input.InitializeIo();
            board.Input.Reset();
            Assert.Equal(byte.MaxValue, board.Input.DeviceTypes[4]);
            Assert.Equal(disconnectFirstJCart ? byte.MaxValue : (byte)0, board.Input.DeviceTypes[5]);
            Assert.Equal(1, board.Input.DeviceTypes[6]);
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Keys = new HashSet<EmulationKey> { EmulationKey.B } }, configuration));
            Assert.Equal(0x40, board.Input.DigitalInputs[6]);
            Assert.Equal(0, board.Input.DigitalInputs[5]);
            Assert.Equal(0, board.Input.DigitalInputs[0]);
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void JCartBindingsOnlyReachEnabledSocketsOnCompatibleCartridges(bool enabled, bool compatible)
    {
        var configuration = CoreSettingsFunctions.Configure(new("MegaDrive", "segaemu",
            Options: new Dictionary<string, string> { [StorageSettingsFunctionsConstants.JCartEnabledOption] = enabled.ToString() },
            Input: new(Controllers:
            [new(0, PeripheralCategory.SegaMegaDriveThreeButton), new(1, PeripheralCategory.SegaMegaDriveThreeButton),
             new(10, PeripheralCategory.SegaMegaDriveThreeButton, Mappings: new Dictionary<string, string> { ["B"] = "Keyboard:A" }),
             new(11, PeripheralCategory.SegaMegaDriveSixButton, Mappings: new Dictionary<string, string> { ["Y"] = "Keyboard:B" })])));
        WithCore(configuration, (core, board) =>
        {
            // Hardware identification remains the responsibility of the loaded cartridge.
            board.Input.Initialize(0x80, RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Functions.InputConfigurationFunctions.Create(
                0x80, 0x80, 2, compatible ? 4u : 0u));
            board.Input.InitializeIo();
            board.Input.Reset();
            Assert.Equal(enabled && compatible ? (byte)0 : byte.MaxValue, board.Input.DeviceTypes[5]);
            Assert.Equal(enabled && compatible ? (byte)1 : byte.MaxValue, board.Input.DeviceTypes[6]);
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Keys = new HashSet<EmulationKey> { EmulationKey.A } }, configuration));
            Assert.Equal(enabled && compatible ? 0x10 : 0, board.Input.DigitalInputs[5]);
            Assert.Equal(0, board.Input.DigitalInputs[6]);
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Keys = new HashSet<EmulationKey> { EmulationKey.B } }, configuration));
            Assert.Equal(0, board.Input.DigitalInputs[5]);
            Assert.Equal(enabled && compatible ? 0x40 : 0, board.Input.DigitalInputs[6]);
            Assert.Equal(0, board.Input.DigitalInputs[0]);
            Assert.Equal(0, board.Input.DigitalInputs[4]);
        });
    }

    [Fact]
    public void JCartSocketsShareThButPreserveIndependentButtonsAfterRestore()
    {
        var configuration = CoreSettingsFunctions.Configure(new("MegaDrive", "segaemu"));
        WithCore(configuration, (_, board) =>
        {
            var input = board.Input;
            input.ConfiguredPadTypes.Fill(0);
            input.Initialize(0x80, new(AutomaticPadType: 0, AdditionalPads: true));
            input.InitializeIo();
            input.Reset();
            Assert.Equal(0, input.DeviceTypes[5]);
            Assert.Equal(0, input.DeviceTypes[6]);
            var cartridge = global::RetroMediaLab.Tests.Emulation.Sega.SegaEmu.SegaBoardTestAccess.ImplementationType(board).GetProperty("_md", Private)!.GetValue(board)!;
            var read = cartridge.GetType().GetMethod("ReadJCart", Private)!;
            var write = cartridge.GetType().GetMethod("WriteJCart", Private)!;
            uint Read() => (uint)read.Invoke(cartridge, [0u])!;
            void Select(uint th) => write.Invoke(cartridge, [0u, th]);

            input.DigitalInputs[5] = 0x40; // A on the first extra controller.
            input.DigitalInputs[6] = 0x80; // Start on the second.
            Select(1);
            Assert.Equal(0x3f7fu, Read());
            Select(0);
            Assert.Equal(0x1323u, Read());
            byte[] saved = new byte[SegaInput.ContextSize];
            input.SaveContext(saved);
            input.DigitalInputs[5] = 0x80;
            input.DigitalInputs[6] = 0x40;
            Assert.Equal(0x2313u, Read());
            input.Reset();
            input.LoadContext(saved);
            Assert.Equal(0x1323u, Read());
            Select(1);
            Assert.Equal(0x3f7fu, Read());
        });
    }

    [Theory]
    [InlineData(true, false, 0x137f)]
    [InlineData(false, true, 0x3f23)]
    [InlineData(true, true, 0x3f7f)]
    public void DisconnectedJCartSocketsKeepTheirDataLinesHigh(bool firstMissing, bool secondMissing, uint expectedLow)
    {
        var configuration = CoreSettingsFunctions.Configure(new("MegaDrive", "segaemu"));
        WithCore(configuration, (_, board) =>
        {
            var input = board.Input;
            input.ConfiguredPadTypes.Fill(0);
            input.ConfiguredPadTypes[2] = firstMissing ? byte.MaxValue : (byte)0;
            input.ConfiguredPadTypes[3] = secondMissing ? byte.MaxValue : (byte)0;
            input.Initialize(0x80, new(AutomaticPadType: 0, AdditionalPads: true));
            input.InitializeIo();
            input.Reset();
            input.DigitalInputs[5] = 0x40;
            input.DigitalInputs[6] = 0x80;
            var cartridge = global::RetroMediaLab.Tests.Emulation.Sega.SegaEmu.SegaBoardTestAccess.ImplementationType(board).GetProperty("_md", Private)!.GetValue(board)!;
            var read = cartridge.GetType().GetMethod("ReadJCart", Private)!;
            var write = cartridge.GetType().GetMethod("WriteJCart", Private)!;
            write.Invoke(cartridge, [0u, 1u]);
            Assert.Equal(0x3f7fu, (uint)read.Invoke(cartridge, [0u])!);
            write.Invoke(cartridge, [0u, 0u]);
            Assert.Equal(expectedLow, (uint)read.Invoke(cartridge, [0u])!);
        });
    }

    [Theory]
    [InlineData("A", 0x0200)]
    [InlineData("B", 0x0100)]
    [InlineData("C", 0x0020)]
    [InlineData("D", 0x0010)]
    [InlineData("E1", 0x2000)]
    [InlineData("E2", 0x1000)]
    [InlineData("Select", 0x0400)]
    [InlineData("Start", 0x0800)]
    public void Xe1ApButtonsReachDistinctHardwareBits(string command, int expected)
    {
        var configuration = CoreSettingsFunctions.Configure(new("MegaDrive", "segaemu", Input: new(Controllers:
            [new(0, PeripheralCategory.SegaXe1Ap, Mappings: new Dictionary<string, string>
                { [SegaInputCommandIds.Xe1Ap + command] = "Keyboard:A" })])));
        WithCore(configuration, (core, board) =>
        {
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Keys = new HashSet<EmulationKey> { EmulationKey.A } }, configuration));
            Assert.Equal(expected, board.Input.DigitalInputs[0]);
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty, configuration));
            Assert.Equal(0, board.Input.DigitalInputs[0]);
        });
    }

    [Fact]
    public void Xe1ApNamedThrottleUsesItsOwnHostAxis()
    {
        var configuration = CoreSettingsFunctions.Configure(new("MegaDrive", "segaemu", Input: new(Controllers:
        [new(0, PeripheralCategory.SegaXe1Ap, Mappings: new Dictionary<string, string>
        {
            ["Xe1Ap.X.Positive"] = "Controller:LeftStickRight", ["Xe1Ap.X.Negative"] = "Controller:LeftStickLeft",
            ["Xe1Ap.Y.Positive"] = "Controller:LeftStickDown", ["Xe1Ap.Y.Negative"] = "Controller:LeftStickUp",
            ["Xe1Ap.Z.Positive"] = "Controller:RightStickUp", ["Xe1Ap.Z.Negative"] = "Controller:RightStickDown"
        })])));
        WithCore(configuration, (core, board) =>
        {
            var physical = EmulationControllerState.Empty with { LeftX = short.MaxValue, RightY = -short.MaxValue };
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with { Controllers = [physical] }, configuration));
            Assert.Equal(255, board.Input.AnalogInputs[0]);
            Assert.Equal(255, board.Input.AnalogInputs[2]);
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Controllers = [physical with { LeftX = -short.MaxValue }] }, configuration));
            Assert.Equal(0, board.Input.AnalogInputs[0]);
            Assert.Equal(255, board.Input.AnalogInputs[2]);
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Controllers = [physical with { RightY = short.MaxValue }] }, configuration));
            Assert.Equal(255, board.Input.AnalogInputs[0]);
            Assert.Equal(0, board.Input.AnalogInputs[2]);
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Xe1ApThrottleRemainsIndependentOfTheMainStick(bool named, bool explicitThrottle)
    {
        var configuration = CoreSettingsFunctions.Configure(new("MegaDrive", "segaemu", Controllers: [PeripheralCategory.SegaXe1Ap]));
        WithCore(configuration, (core, board) =>
        {
            var commands = new Dictionary<string, float>();
            if (named) commands["Xe1Ap.A"] = 1;
            if (explicitThrottle) commands["Xe1Ap.Z"] = 1;
            var physical = EmulationControllerState.Empty with
                { LeftX = short.MaxValue, LeftY = -short.MaxValue, RightY = -short.MaxValue,
                    Controls = new EmulationControllerControls(commands) };
            Poll(core, EmulationInputSnapshot.Empty with { Controllers = [physical] });
            Assert.Equal(255, board.Input.AnalogInputs[0]);
            Assert.Equal(0, board.Input.AnalogInputs[1]);
            Assert.Equal(255, board.Input.AnalogInputs[2]);
            Poll(core, EmulationInputSnapshot.Empty with { Controllers = [physical with { LeftX = -short.MaxValue }] });
            Assert.Equal(0, board.Input.AnalogInputs[0]);
            Assert.Equal(255, board.Input.AnalogInputs[2]);
        });
    }

    [Theory]
    [InlineData(PeripheralCategory.None)]
    [InlineData(PeripheralCategory.SegaMegaDriveSixButton)]
    public void TwoJustifiersHaveIndependentSdkBindingsAndHardwarePackets(PeripheralCategory portA)
    {
        var configuration = CoreSettingsFunctions.Configure(new("MegaDrive", "segaemu", Input: new(Controllers:
        [new(0, portA),
         new(1, PeripheralCategory.SegaJustifier, Mappings: new Dictionary<string, string>
            { ["Justifier.Trigger"] = "Keyboard:Z", ["Justifier.Start"] = "Keyboard:Return", ["Justifier.X.Positive"] = "Keyboard:A" }),
         new(13, PeripheralCategory.SegaJustifier, Mappings: new Dictionary<string, string>
            { ["Justifier.Trigger"] = "Keyboard:X", ["Justifier.Start"] = "Keyboard:Tab", ["Justifier.X.Negative"] = "Keyboard:B" })])));
        var settings = InputSettingsFunctions.Describe(configuration);
        Assert.Equal(3, settings.ControllerPorts.Count);
        Assert.Equal("B-2", settings.ControllerPorts[2].DisplayName);
        configuration = InputSettingsFunctions.Apply(configuration, settings);
        WithCore(configuration, (core, board) =>
        {
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Keys = new HashSet<EmulationKey> { EmulationKey.A, EmulationKey.B, EmulationKey.Z, EmulationKey.Tab } }, configuration));
            Assert.Equal(0x40, board.Input.DigitalInputs[4]);
            Assert.Equal(0x80, board.Input.DigitalInputs[5]);
            Assert.True(board.Input.AnalogInputs[8] > board.Input.AnalogInputs[10]);
            board.Input.justifier_write(0, 0x60);
            Assert.Equal(0x72, board.Input.justifier_read());
            board.Input.justifier_write(0x20, 0x60);
            Assert.Equal(0x71, board.Input.justifier_read());

            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Keys = new HashSet<EmulationKey> { EmulationKey.Return, EmulationKey.X } }, configuration));
            board.Input.justifier_write(0, 0x60);
            Assert.Equal(0x71, board.Input.justifier_read());
            board.Input.justifier_write(0x20, 0x60);
            Assert.Equal(0x72, board.Input.justifier_read());
        });
    }

    [Fact]
    public void ModeIsRoutedToTheSixButtonExtendedNibble()
    {
        var configuration = CoreSettingsFunctions.Configure(new("MegaDrive", "segaemu", Input: new(Controllers:
            [new(0, PeripheralCategory.SegaMegaDriveSixButton,
                Mappings: new Dictionary<string, string> { ["Select"] = "Keyboard:Tab" })])));
        WithCore(configuration, (core, board) =>
        {
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Keys = new HashSet<EmulationKey> { EmulationKey.Tab } }, configuration));
            Assert.Equal(0x800, board.Input.DigitalInputs[0]);
            for (int pulse = 0; pulse < 3; pulse++)
            {
                board.Input.gamepad_write(0, 0, 0x40);
                board.Input.gamepad_write(0, 0x40, 0x40);
            }
            Assert.Equal(0x77, board.Input.gamepad_read(0));
        });
    }

    [Theory]
    [InlineData(PeripheralCategory.SegaMasterTap, "MasterSystem")]
    [InlineData(PeripheralCategory.SegaTeamPlayer, "MegaDrive")]
    [InlineData(PeripheralCategory.SegaWayPlay, "MegaDrive")]
    public void EmptyAdapterSocketDoesNotShiftItsNeighbours(PeripheralCategory adapter, string model)
    {
        var pad = adapter == PeripheralCategory.SegaMasterTap ? PeripheralCategory.SegaMasterSystemController : PeripheralCategory.SegaMegaDriveSixButton;
        var bindings = new List<ControllerBinding>
        {
            new(0, adapter), new(1, adapter == PeripheralCategory.SegaWayPlay ? PeripheralCategory.None : pad,
                Mappings: new Dictionary<string, string> { ["B"] = "Keyboard:F" })
        };
        for (int socket = 0; socket < 4; socket++)
            bindings.Add(new(2 + socket, socket == 1 ? PeripheralCategory.None : pad,
                Mappings: new Dictionary<string, string> { ["B"] = "Keyboard:" + (EmulationKey)((int)EmulationKey.A + socket) }));
        var configuration = CoreSettingsFunctions.Configure(new(model, "segaemu", Input: new(Controllers: bindings)));
        Assert.DoesNotContain(SegaInputTopology.Players(configuration), player => player.Peripheral == PeripheralCategory.None);
        WithCore(configuration, (core, board) =>
        {
            var input = board.Input;
            Assert.Equal(0xff, input.DeviceTypes[1]);
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Keys = new HashSet<EmulationKey> { EmulationKey.C } }, configuration));
            Assert.Equal(0x10, input.DigitalInputs[2]);
            Assert.Equal(0, input.DigitalInputs[0]);
            Assert.Equal(0, input.DigitalInputs[1]);
            Assert.Equal(0, input.DigitalInputs[3]);
            if (adapter != PeripheralCategory.SegaWayPlay)
            {
                Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                    { Keys = new HashSet<EmulationKey> { EmulationKey.F } }, configuration));
                Assert.Equal(0x10, input.DigitalInputs[4]);
                Assert.Equal(0, input.DigitalInputs[2]);
                Assert.Equal(0, input.DigitalInputs[3]);
            }
            if (adapter == PeripheralCategory.SegaMasterTap)
            {
                input.mastertap_1_write(0x40, 0x40); input.mastertap_1_write(0, 0x40);
                Assert.Equal(0x7f, input.mastertap_1_read());
            }
            if (adapter == PeripheralCategory.SegaWayPlay)
            {
                input.wayplay_2_write(0x10, 0x70);
                Assert.Equal(0x7f, input.wayplay_1_read());
            }
            byte[] saved = new byte[RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input.SegaInput.ContextSize];
            input.SaveContext(saved); input.Reset(); input.LoadContext(saved);
            Assert.Equal(0xff, input.DeviceTypes[1]);
            byte[] restored = new byte[saved.Length]; input.SaveContext(restored);
            Assert.Equal(saved, restored);
        });
    }

    [Fact]
    public void DisconnectedFirstPortDoesNotConsumeTheSecondPortsMappedInput()
    {
        var configuration = CoreSettingsFunctions.Configure(new("MasterSystem", "segaemu", Input: new(Controllers:
            [new(0, PeripheralCategory.None), new(1, PeripheralCategory.SegaMasterSystemController,
                Mappings: new Dictionary<string, string> { ["B"] = "Keyboard:Z" })])));
        var mapped = SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
            { Keys = new HashSet<EmulationKey> { EmulationKey.Z } }, configuration);
        WithCore(configuration, (core, board) =>
        {
            Poll(core, mapped);
            Assert.Equal(0xff, board.Input.DeviceTypes[0]);
            Assert.Equal(2, board.Input.DeviceTypes[4]);
            Assert.Equal(0x10, board.Input.DigitalInputs[4]);
            Assert.Equal(0, board.Input.DigitalInputs[0]);
        });
    }

    [Fact]
    public void ChangingControllerUpdatesTheActiveHardwareOnItsActualPort()
    {
        var configuration = CoreSettingsFunctions.Configure(new("MasterSystem", "segaemu"));
        WithCore(configuration, (core, board) =>
        {
            core.SetControllerPortDevice(1, PeripheralCategory.SegaSportsPad);
            Assert.Equal(6, board.Input.DeviceTypes[4]);
            Assert.Equal(2, board.Input.DeviceTypes[0]);
            Assert.Equal(128, board.Input.AnalogInputs[8]);
            Assert.Equal(128, board.Input.AnalogInputs[9]);
            Poll(core, EmulationInputSnapshot.Empty with { Controllers = [EmulationControllerState.Empty,
                EmulationControllerState.Empty with { Pointer = new(2, -2, 0, false, false, false) }] });
            Assert.Equal(130, board.Input.AnalogInputs[8]);
            Assert.Equal(130, board.Input.AnalogInputs[9]);
            core.SetControllerPortDevice(1, PeripheralCategory.SegaMasterSystemController);
            Assert.Equal(2, board.Input.DeviceTypes[4]);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SportsPadMouseCountersWrapAndRemainStillWithoutMovement(bool projected)
    {
        var configuration = CoreSettingsFunctions.Configure(new("MasterSystem", "segaemu", Input: new(Controllers:
            [new(0, PeripheralCategory.SegaSportsPad, Mappings: new Dictionary<string, string>
            {
                ["SportsPad.Button1"] = "Mouse:Left", ["SportsPad.X.Positive"] = "Mouse:MoveRight", ["SportsPad.X.Negative"] = "Mouse:MoveLeft",
                ["SportsPad.Y.Positive"] = "Mouse:MoveDown", ["SportsPad.Y.Negative"] = "Mouse:MoveUp"
            })])));
        WithCore(configuration, (core, board) =>
        {
            for (int step = 0; step < 140; step++)
            {
                var input = EmulationInputSnapshot.Empty with { Pointer = new(1, -1, 0, false, false, false) };
                Poll(core, projected ? SnapshotMapper.Apply(input, configuration) : input with
                    { Controllers = [EmulationControllerState.Empty with { Pointer = new(2, -2, 0, false, false, false) }] });
            }
            Assert.Equal(152, board.Input.AnalogInputs[0]);
            Assert.Equal(152, board.Input.AnalogInputs[1]);
            var stopped = EmulationInputSnapshot.Empty with { Pointer = new(0, 0, 0, true, false, false) };
            Poll(core, projected ? SnapshotMapper.Apply(stopped, configuration) : stopped);
            Assert.Equal(152, board.Input.AnalogInputs[0]);
            Assert.Equal(152, board.Input.AnalogInputs[1]);
            if (projected) Assert.Equal(0x10, board.Input.DigitalInputs[0]);
        });
    }

    [Fact]
    public void MarkIiiDoesNotOfferPeripheralsRequiringItsAbsentThSignal()
    {
        var choices = InputSettingsFunctions.Describe(CoreSettingsFunctions.Configure(new("MarkIII", "segaemu")))
            .ControllerPorts.SelectMany(port => port.ControllerChoices).Select(choice => choice.Id).ToHashSet();
        Assert.Contains(nameof(PeripheralCategory.SegaPaddleControl), choices);
        Assert.DoesNotContain(nameof(PeripheralCategory.SegaLightPhaser), choices);
        Assert.DoesNotContain(nameof(PeripheralCategory.SegaSportsPad), choices);
        Assert.DoesNotContain(nameof(PeripheralCategory.SegaMasterTap), choices);
        Assert.DoesNotContain(nameof(PeripheralCategory.SegaGraphicBoard), choices);
    }

    [Theory]
    [InlineData("Sc3000")]
    [InlineData("Sf7000")]
    public void ComputerKeyboardIsSeparateFromItsJoystickPorts(string model)
    {
        var configuration = CoreSettingsFunctions.Configure(new(model, "segaemu"));
        var settings = InputSettingsFunctions.Describe(configuration);
        Assert.NotEmpty(settings.Keyboard!.Definitions);
        Assert.Equal(2, settings.ControllerPorts.Count);
        foreach (var port in settings.ControllerPorts)
        {
            Assert.Contains(port.ControllerChoices, choice => choice.Id == nameof(PeripheralCategory.SegaSg1000Joystick));
            Assert.DoesNotContain(port.ControllerChoices, choice => choice.Id == nameof(PeripheralCategory.SegaSc3000Keyboard));
        }
    }

    [Theory]
    [InlineData("Sg1000")]
    [InlineData("MarkIII")]
    [InlineData("MasterSystem")]
    [InlineData("MasterSystemII")]
    public void ConsolePauseIsMappedAsAControllerCommandWithoutReset(string model)
    {
        var configuration = CoreSettingsFunctions.Configure(new(model, "segaemu", Input: new(Controllers:
            [new(0, PeripheralCategory.Automatic, Mappings: new Dictionary<string, string> { ["ConsolePause"] = "Keyboard:P" })])));
        var firstPort = InputSettingsFunctions.Describe(configuration).ControllerPorts[0];
        Assert.Contains(firstPort.Bindings.Definitions, definition => definition.Id == "ConsolePause");
        WithCore(configuration, (core, board) =>
        {
            var pause = global::RetroMediaLab.Tests.Emulation.Sega.SegaEmu.SegaBoardTestAccess.ImplementationType(board).GetProperty("PauseInterruptPressed", Private)!;
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Keys = new HashSet<EmulationKey> { EmulationKey.P } }, configuration));
            Assert.True((bool)pause.GetValue(board)!);
            Assert.False((bool)global::RetroMediaLab.Tests.Emulation.Sega.SegaEmu.SegaBoardTestAccess.ImplementationType(board).GetProperty("ConsoleResetPressed", Private)!.GetValue(board)!);
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty, configuration));
            Assert.False((bool)pause.GetValue(board)!);
        });
    }

    [Fact]
    public void GameGearStartRemainsAnIntegratedControllerButton()
    {
        var configuration = CoreSettingsFunctions.Configure(new("GameGear", "segaemu", Input: new(Controllers:
            [new(0, PeripheralCategory.SegaGameGearController, Mappings: new Dictionary<string, string> { ["Start"] = "Keyboard:P" })])));
        var port = InputSettingsFunctions.Describe(configuration).ControllerPorts[0];
        Assert.Contains(port.Bindings.Definitions, definition => definition.Id == "Start");
        Assert.DoesNotContain(port.Bindings.Definitions, definition => definition.Id == "ConsoleReset");
        WithCore(configuration, (core, board) =>
        {
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Keys = new HashSet<EmulationKey> { EmulationKey.P } }, configuration));
            Assert.Equal(0x80, board.Input.DigitalInputs[0]);
        });
    }

    [Fact]
    public void TerebiAxesBelongToCartridgePointerSettingsAndPreservePadBindings()
    {
        var configuration = CoreSettingsFunctions.Configure(new("Sg1000", "segaemu",
            Input: new(TerebiStylusBinding: "Keyboard:Z", MouseBindings: new Dictionary<string, string>
                { ["TerebiOekaki.X.Positive"] = "Keyboard:Right", ["TerebiOekaki.Y.Negative"] = "Keyboard:Up" })));
        var settings = InputSettingsFunctions.Describe(configuration);
        Assert.DoesNotContain(settings.ControllerPorts.SelectMany(port => port.ControllerChoices),
            choice => choice.Id == nameof(PeripheralCategory.SegaTerebiOekaki));
        Assert.Equal(5, settings.Mouse!.Definitions.Count);
        var mapped = SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
            { Keys = new HashSet<EmulationKey> { EmulationKey.Right, EmulationKey.Up, EmulationKey.Z } }, configuration);
        Assert.Equal(1f, mapped.Controllers[0].Controls["TerebiOekaki.X"]);
        Assert.Equal(-1f, mapped.Controllers[0].Controls["TerebiOekaki.Y"]);
        Assert.Equal(1f, mapped.Controllers[0].Controls["TerebiOekaki.Pen"]);
    }

    public static IEnumerable<object[]> ActivatorZones => Enumerable.Range(0, 16).Select(zone => new object[] { zone });

    [Theory, MemberData(nameof(ActivatorZones))]
    public void EveryActivatorZoneReachesItsOwnHardwareBit(int zone)
    {
        var binding = new ControllerBinding(0, PeripheralCategory.SegaActivator, Mappings:
            new Dictionary<string, string> { [ActivatorCommandIds.Zones[zone]] = "Keyboard:A" });
        var configuration = CoreSettingsFunctions.Configure(new("MegaDrive", "segaemu", Input: new(Controllers: [binding])));
        WithCore(configuration, (core, board) =>
        {
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Keys = new HashSet<EmulationKey> { EmulationKey.A } }, configuration));
            Assert.Equal((ushort)(1 << zone), board.Input.DigitalInputs[0]);
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty, configuration));
            Assert.Equal(0, board.Input.DigitalInputs[0]);
        });
    }

    [Theory]
    [InlineData("MegaDrive", PeripheralCategory.SegaMegaMouse, "MegaMouse.", "Left", 0x10)]
    [InlineData("MasterSystem", PeripheralCategory.SegaGraphicBoard, "GraphicBoard.", "Pen", 4)]
    [InlineData("MasterSystem", PeripheralCategory.SegaLightPhaser, "LightPhaser.", "Trigger", 0x40)]
    public void TwoMappedPointersReceiveIndependentAxesAndButtons(string model, PeripheralCategory type, string prefix, string button, int mask)
    {
        var configuration = CoreSettingsFunctions.Configure(new(model, "segaemu", Input: new(Controllers:
        [new(0, type, Mappings: new Dictionary<string, string>
            { [prefix + "X.Positive"] = "Keyboard:A", [prefix + button] = "Keyboard:C" }),
         new(1, type, Mappings: new Dictionary<string, string>
            { [prefix + "X.Positive"] = "Keyboard:B", [prefix + button] = "Keyboard:D" })])));
        WithCore(configuration, (core, board) =>
        {
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Keys = new HashSet<EmulationKey> { EmulationKey.A, EmulationKey.C } }, configuration));
            Assert.True(board.Input.AnalogInputs[0] > board.Input.AnalogInputs[8]);
            Assert.Equal(mask, board.Input.DigitalInputs[0]);
            Assert.Equal(0, board.Input.DigitalInputs[4]);
        });
    }

    [Theory]
    [InlineData(PeripheralCategory.SegaTeamPlayer, "MegaDrive")]
    [InlineData(PeripheralCategory.SegaMasterTap, "MasterSystem")]
    public void TwoAdaptersExposeEightIndependentPlayers(PeripheralCategory adapter, string model)
    {
        var bindings = new List<ControllerBinding> { new(0, adapter), new(1, adapter) };
        var pad = adapter == PeripheralCategory.SegaMasterTap ? PeripheralCategory.SegaMasterSystemController : PeripheralCategory.SegaMegaDriveSixButton;
        for (int child = 2; child < 10; child++) bindings.Add(new(child, pad,
            Mappings: new Dictionary<string, string> { ["B"] = "Keyboard:" + (EmulationKey)((int)EmulationKey.A + child - 2) }));
        var configuration = CoreSettingsFunctions.Configure(new(model, "segaemu", Input: new(Controllers: bindings)));
        Assert.Equal(10, InputSettingsFunctions.Describe(configuration).ControllerPorts.Count);
        var physical = EmulationInputSnapshot.Empty with { Keys = new HashSet<EmulationKey> { EmulationKey.H } };
        var mapped = SnapshotMapper.Apply(physical, configuration);
        Assert.Equal(8, mapped.Controllers.Count);
        Assert.All(mapped.Controllers.Take(7), player => Assert.Equal(0u, player.Buttons));
        Assert.Equal(1u, mapped.Controllers[7].Buttons);
        WithCore(configuration, (core, board) =>
        {
            Poll(core, mapped);
            Assert.Equal(0x10, board.Input.DigitalInputs[7]);
            Assert.Equal(0, board.Input.DigitalInputs[6]);
        });
    }

    [Fact]
    public void PicoStorywareAndPageCommandsAreIndependentOfMouseButtons()
    {
        var configuration = CoreSettingsFunctions.Configure(new("Pico", "segaemu", Input: new(Controllers:
            [new(0, PeripheralCategory.SegaPico, Mappings: new Dictionary<string, string>
                { ["Pico.Storyware"] = "Keyboard:A", ["Pico.NextPage"] = "Keyboard:B", ["Pico.Pen"] = "Keyboard:C" })])));
        WithCore(configuration, (core, board) =>
        {
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty, configuration));
            short initialY = board.Input.AnalogInputs[1];
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Keys = new HashSet<EmulationKey> { EmulationKey.A, EmulationKey.B, EmulationKey.C } }, configuration));
            Assert.Equal(initialY + 252, board.Input.AnalogInputs[1]);
            Assert.Equal(1, board.PicoPage);
            Assert.Equal(0x80, board.Input.DigitalInputs[0]);
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Keys = new HashSet<EmulationKey> { EmulationKey.B } }, configuration));
            Assert.Equal(1, board.PicoPage);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void KeyboardAndSelectedControllerReachTheEmulatedPad(bool controller)
    {
        var binding = new ControllerBinding(0, PeripheralCategory.SegaMegaDriveSixButton, "selected",
            new Dictionary<string, string> { ["B"] = "Keyboard:A", ["A"] = "Controller:ButtonA" });
        var configuration = CoreSettingsFunctions.Configure(new("MegaDrive", "segaemu",
            Controllers: [PeripheralCategory.SegaMegaDriveSixButton],
            Input: new(Controllers: [binding])));
        WithCore(configuration, (core, board) =>
        {
            var physical = EmulationInputSnapshot.Empty with
            {
                Keys = controller ? new HashSet<EmulationKey>() : new HashSet<EmulationKey> { EmulationKey.A },
                Controllers = [EmulationControllerState.Empty with { DeviceId = "other", Buttons = 0xffff },
                    EmulationControllerState.Empty with { DeviceId = "selected", Buttons = controller ? 1u << 8 : 0 }]
            };
            Poll(core, SnapshotMapper.Apply(physical, configuration));
            Assert.Equal(controller ? 0x20 : 0x10, board.Input.DigitalInputs[0]);
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty, configuration));
            Assert.Equal(0, board.Input.DigitalInputs[0]);
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void MegaMouseNamedCommandsPreserveVerticalDirectionAndRange(bool named, bool inverted)
    {
        var mappings = named ? new Dictionary<string, string>
        {
            ["MegaMouse.Left"] = "Mouse:Left", ["MegaMouse.X.Positive"] = "Mouse:MoveRight", ["MegaMouse.X.Negative"] = "Mouse:MoveLeft",
            ["MegaMouse.Y.Positive"] = "Mouse:MoveDown", ["MegaMouse.Y.Negative"] = "Mouse:MoveUp"
        } : null;
        var configuration = CoreSettingsFunctions.Configure(new("MegaDrive", "segaemu",
            Options: new Dictionary<string, string> { ["segaemu_invert_mouse"] = inverted ? "enabled" : "disabled" },
            Input: new(Controllers: [new(0, PeripheralCategory.SegaMegaMouse, Mappings: mappings)])));
        WithCore(configuration, (core, board) =>
        {
            Poll(core, named ? SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Pointer = new(200, 20, 0, true, false, false) }, configuration)
                : EmulationInputSnapshot.Empty with { Controllers = [EmulationControllerState.Empty with { Pointer = new(255, 40, 0, true, false, false) }] });
            Assert.Equal(255, board.Input.AnalogInputs[0]);
            Assert.Equal(inverted ? 40 : -40, board.Input.AnalogInputs[1]);
            Poll(core, named ? SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
                { Pointer = new(-200, -200, 0, false, false, false) }, configuration)
                : EmulationInputSnapshot.Empty with { Controllers = [EmulationControllerState.Empty with { Pointer = new(-255, -255, 0, false, false, false) }] });
            Assert.Equal(-255, board.Input.AnalogInputs[0]);
            Assert.Equal(inverted ? -255 : 255, board.Input.AnalogInputs[1]);
        });
    }

    [Theory]
    [InlineData(PeripheralCategory.SegaMegaMouse)]
    [InlineData(PeripheralCategory.SegaMenacer)]
    [InlineData(PeripheralCategory.SegaLightPhaser)]
    [InlineData(PeripheralCategory.SegaPaddleControl)]
    [InlineData(PeripheralCategory.SegaSportsPad)]
    [InlineData(PeripheralCategory.SegaXe1Ap)]
    public void MappedMouseButtonsAndMovementReachCoreReaders(PeripheralCategory peripheral)
    {
        string prefix = SegaSpecializedInputCommands.Prefix(peripheral)!;
        string button = peripheral switch
        {
            PeripheralCategory.SegaMegaMouse => "Left", PeripheralCategory.SegaXe1Ap => "A",
            PeripheralCategory.SegaMenacer or PeripheralCategory.SegaLightPhaser => "Trigger", _ => "Button1"
        };
        int port = peripheral == PeripheralCategory.SegaMenacer ? 1 : 0;
        string model = peripheral is PeripheralCategory.SegaSportsPad or PeripheralCategory.SegaPaddleControl or PeripheralCategory.SegaLightPhaser ? "MasterSystem" : "MegaDrive";
        var mappings = new Dictionary<string, string>
        {
            [prefix + button] = "Keyboard:A", [prefix + "X.Positive"] = "Mouse:MoveRight", [prefix + "X.Negative"] = "Mouse:MoveLeft"
        };
        if (peripheral != PeripheralCategory.SegaPaddleControl)
        {
            mappings[prefix + "Y.Positive"] = "Mouse:MoveDown";
            mappings[prefix + "Y.Negative"] = "Mouse:MoveUp";
        }
        var configuration = CoreSettingsFunctions.Configure(new(model, "segaemu", Input: new(Controllers: [new(port, peripheral, Mappings: mappings)])));
        var projection = new SegaInputProjection();
        WithCore(configuration, (core, board) =>
        {
            short ReadAt(uint device, uint id) => (short)typeof(ManagedCore).GetMethod("ReadEmulatedInput", Private)!.Invoke(core, [(uint)port, device, 0u, id])!;
            bool relative = peripheral is PeripheralCategory.SegaMegaMouse or PeripheralCategory.SegaSportsPad;
            Poll(core, projection.MapInput(EmulationInputSnapshot.Empty with
            {
                Keys = new HashSet<EmulationKey> { EmulationKey.A },
                Pointer = new(12, -4, 0, false, false, false)
            }, configuration));
            if (peripheral == PeripheralCategory.SegaXe1Ap) Assert.Equal(0x0200, board.Input.DigitalInputs[0]);
            else Assert.Equal(1, ReadAt(2, 2));
            Assert.True(ReadAt(relative ? 2u : 6u, 0) > 0);
            if (peripheral != PeripheralCategory.SegaPaddleControl) Assert.True(ReadAt(relative ? 2u : 6u, 1) < 0);
            Poll(core, projection.MapInput(EmulationInputSnapshot.Empty, configuration));
            Assert.Equal(0, ReadAt(2, 2));
            if (relative) Assert.Equal(0, ReadAt(2, 0));
        });
    }

    [Fact]
    public void RemappedKeyboardReachesSc3000MatrixOwner()
    {
        var configuration = CoreSettingsFunctions.Configure(new("Sc3000", "segaemu",
            Input: new(KeyboardBindings: new Dictionary<string, string> { ["F1"] = "Keyboard:F2" })));
        WithCore(configuration, (core, board) =>
        {
            Poll(core, SnapshotMapper.Apply(EmulationInputSnapshot.Empty with
            { Keys = new HashSet<EmulationKey> { EmulationKey.F2 } }, configuration));
            var computer = Assert.IsType<RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sc3000.Sc3000Machine>(board);
            Assert.Contains(EmulationKey.F1, computer.Keys);
            Assert.DoesNotContain(EmulationKey.F2, computer.Keys);
        });
    }

    [Fact]
    public void Sc3000RestoresAdditionalRamAndKeyboardPpi()
    {
        var configuration = CoreSettingsFunctions.Configure(new("Sc3000", "segaemu"));
        WithCore(configuration, (_, board) =>
        {
            var computer = Assert.IsType<RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sc3000.Sc3000Machine>(board);
            var ram = (byte[])global::RetroMediaLab.Tests.Emulation.Sega.SegaEmu.SegaBoardTestAccess.ImplementationType(board).GetField("work_ram", Private)!.GetValue(board)!;
            var ppi = (RetroMediaLab.Chips.IO.Intel.MCS80.Chip8255.Services.Ppi8255)computer.GetType().GetField("_ppi", Private)!.GetValue(computer)!;
            ram[0x8123] = 0x5a;
            ram[0xfffe] = 0xa5;
            ppi.Write(3, 0x80);
            ppi.Write(2, 5);
            byte[] expectedPpi = new byte[ppi.ContextSize];
            ppi.SaveContext(expectedPpi);
            byte[] state = new byte[board.StateSize];
            board.SaveState(state);
            ram[0x8123] = ram[0xfffe] = 0;
            ppi.Reset();
            Assert.NotEqual(0, board.LoadState(state));
            Assert.Equal(0x5a, ram[0x8123]);
            Assert.Equal(0xa5, ram[0xfffe]);
            byte[] actualPpi = new byte[ppi.ContextSize];
            ppi.SaveContext(actualPpi);
            Assert.Equal(expectedPpi, actualPpi);
        });
    }

    private static void Poll(ManagedCore core, EmulationInputSnapshot input)
    {
        core.SetInput(input);
        typeof(ManagedCore).GetMethod("PollInputs", Private)!.Invoke(core, null);
    }

    private static short Read(ManagedCore core, uint device, uint id) =>
        (short)typeof(ManagedCore).GetMethod("ReadEmulatedInput", Private)!.Invoke(core, [0u, device, 0u, id])!;

    private static void WithCore(MachineConfiguration configuration, Action<ManagedCore, ISegaMachine> action)
    {
        ManagedCore? core = null;
        ISegaMachine? board = null;
        bool transferred = false;
        try
        {
            core = new();
            typeof(ManagedCore).GetField("_configuration", Private)!.SetValue(core, configuration);
            var settings = (SystemConfiguration)typeof(ManagedCore).GetMethod("CreateSettings", Private)!.Invoke(core, null)!;
            typeof(ManagedCore).GetField("_settings", Private)!.SetValue(core, settings);
            var bitmap = (byte[])typeof(ManagedCore).GetField("_bitmap", Private)!.GetValue(core)!;
            board = BoardFactory.Create(configuration.Model, new(settings, bitmap, 1024, 626, 4096, 44100,
                _ => null, (_, _) => 0, CancellationToken.None));
            byte hardware = configuration.Model switch { "Sg1000" or "Sc3000" => 1, "MarkIII" => 0x10,
                "MasterSystem" => 0x20, "MasterSystemII" => 0x21, "GameGear" => 0x40, "Pico" => 0x82, _ => 0x80 };
            string path = hardware == 0x40 ? "route.gg" : hardware < 0x80 ? "route.sms" : "route.md";
            Assert.True(board.Load(path, MachineIntegrationTests.Program(hardware)));
            board.RefreshConfiguration();
            typeof(ManagedCore).GetField("_system", Private)!.SetValue(core, board);
            transferred = true;
            action(core, board);
        }
        finally { try { core?.Dispose(); } finally { if (!transferred) board?.Dispose(); } }
    }
}
