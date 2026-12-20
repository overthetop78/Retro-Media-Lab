using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

using RetroMediaLab.Emulation.Sega.Emulators.Common.Interop.Services;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

internal sealed partial class ManagedCore
{
    private static readonly IReadOnlyDictionary<uint, EmulationKey> KeyboardMap = RetroMediaLab.Emulation.Sega.Common.Functions.ControllerFunctions.CreateNativeKeyMap().ToDictionary(pair => pair.Value, pair => pair.Key);
    private ReadOnlySpan<byte> input_dev => _system!.Input.DeviceTypes;
    private ArrayPointer<ushort> input_pad => new(_system!.Input.DigitalInputs);
    private Span<short> input_analog => _system!.Input.AnalogInputs;
    private int viewport_w => _system!.Video.ViewportWidth;
    private int viewport_h => _system!.Video.ViewportHeight;
    private byte pico_current { get => _system!.PicoPage; set => _system!.PicoPage = value; }
    private int retro_gun_mode => GetOption("gun_input") == "lightgun" ? 1 : 0;
    private int invert_mouse => GetOption("invert_mouse") == "enabled" ? 1 : 0;
    private static int abs(int value) => Math.Abs(value);

    private void PollInputs()
    {
        lock (_inputGate)
        {
            _polledInput = _pendingInput;
            _pendingInput = ConsumePointing(_pendingInput);
        }
        osd_input_update_internal_bitmasks();
        if (_system is not { } board)
            return;

        uint buttons = _polledInput.Controllers.Count > 0 ? _polledInput.Controllers[0].Buttons : 0;
        board.ConsolePausePressed = (buttons & (1u << 3)) != 0;
        board.ConsoleResetPressed = (buttons & (1u << 2)) != 0;
        if (board is ISegaComputer computer)
            computer.Keys = _polledInput.Keys;
    }
    private static EmulationInputSnapshot ConsumePointing(EmulationInputSnapshot input) =>
        input.Controllers.Any(item => item.Pointer is { } p && (p.DeltaX != 0 || p.DeltaY != 0 || p.Wheel != 0 || p.HorizontalWheel != 0))
            ? input with { Controllers = input.Controllers.Select(item => item.Pointer is { } pointer
                ? item with { Pointer = pointer with { DeltaX = 0, DeltaY = 0, Wheel = 0, HorizontalWheel = 0 } } : item).ToArray() } : input;

    private EmulationPointerState Pointing(uint port) => port < _polledInput.Controllers.Count
        ? _polledInput.Controllers[(int)port].Pointer ?? EmulationInputSnapshot.Empty.Pointer : EmulationInputSnapshot.Empty.Pointer;

    private short ReadPointingAxis(int player, uint axis) =>
        player < _polledInput.Controllers.Count ? axis == 0 ? _polledInput.Controllers[player].LeftX : _polledInput.Controllers[player].LeftY : (short)0;
    private short ReadEmulatedInput(uint port, uint device, uint index, uint id)
    {
        static short Bool(bool value) => value ? (short)1 : (short)0;
        device &= 255;
        EmulationInputSnapshot snapshot = _polledInput;
        if (device == 3)
            return KeyboardMap.TryGetValue(id, out EmulationKey key) ? Bool(snapshot.Keys.Contains(key)) : (short)0;
        var pointer = Pointing(port);
        if (device == 2)
            return id switch
            {
                0 => (short)Math.Clamp(pointer.DeltaX, short.MinValue, short.MaxValue),
                1 => (short)Math.Clamp(pointer.DeltaY, short.MinValue, short.MaxValue),
                2 => Bool(pointer.Left), 3 => Bool(pointer.Right), 4 => Bool(pointer.Wheel > 0),
                5 => Bool(pointer.Wheel < 0), 6 => Bool(pointer.Middle), _ => 0
            };
        if (device == 4)
            return id switch { 13 => ReadPointingAxis((int)port, 0), 14 => ReadPointingAxis((int)port, 1), 2 => Bool(pointer.Left), 4 => Bool(pointer.Right), 3 => Bool(pointer.Middle), _ => 0 };
        if (device == 6)
            return id switch { 0 => ReadPointingAxis((int)port, 0), 1 => ReadPointingAxis((int)port, 1), 2 => Bool(pointer.Left), _ => 0 };
        return port < snapshot.Controllers.Count ? ExternalHostCallbacks.ReadControllerState(snapshot.Controllers[(int)port], device, index, id) : (short)0;
    }

    private static (byte System, byte PadType) ControllerType(PeripheralCategory peripheral) => peripheral switch
    {
        PeripheralCategory.None => (0, (byte)SegaInputDeviceType.None),
        PeripheralCategory.SegaMegaMouse => (2, 3), PeripheralCategory.SegaMenacer => (3, 3),
        PeripheralCategory.SegaXe1Ap => (5, 3), PeripheralCategory.SegaActivator => (6, 3),
        PeripheralCategory.SegaLightPhaser => (7, 3), PeripheralCategory.SegaPaddleControl => (8, 3),
        PeripheralCategory.SegaSportsPad => (9, 3),
        PeripheralCategory.SegaJustifier => (4, 3), PeripheralCategory.SegaGraphicBoard => (10, 3),
        PeripheralCategory.SegaSmashController => (11, 3), PeripheralCategory.SegaMasterTap => (12, 2),
        PeripheralCategory.SegaTeamPlayer => (13, 3), PeripheralCategory.SegaWayPlay => (14, 3),
        PeripheralCategory.SegaMegaDriveSixButton or PeripheralCategory.SegaArcadePowerStickSixButton => (1, 1),
        PeripheralCategory.SegaMegaDriveThreeButton or PeripheralCategory.SegaArcadePowerStick => (1, 0),
        PeripheralCategory.SegaSg1000Joystick or PeripheralCategory.SegaSg1000IiJoypad or PeripheralCategory.SegaMasterSystemController or PeripheralCategory.SegaGameGearController or PeripheralCategory.SegaControlStick => (1, 2),
        _ => (1, 3)
    };
    public void SetControllerPortDevice(int port, PeripheralCategory peripheral)
    {
        _configuration = RetroMediaLab.Emulation.Sega.Common.Functions.ControllerFunctions.WithControllerType(_configuration!, port, peripheral);
        if (_saturn is not null)
        {
            SetSaturnController(port, peripheral);
            return;
        }
        if (_configuration.Model == ModelConstants.Dreamcast)
        {
            ConfigureDreamcastPorts();
            RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleMachine.ReconnectPort(port);
            return;
        }
        var input = _system!.Input;
        Span<byte> previousDevices = stackalloc byte[input.DeviceTypes.Length];
        Span<byte> previousPorts = stackalloc byte[input.PortSystems.Length];
        input.DeviceTypes.CopyTo(previousDevices);
        input.PortSystems.CopyTo(previousPorts);
        var settings = CreateSettings();
        settings.PadTypes.CopyTo(_settings.PadTypes, 0);
        settings.PortSystems.CopyTo(_settings.PortSystems, 0);
        settings.PadTypes.AsSpan().CopyTo(_system!.Input.ConfiguredPadTypes);
        settings.PortSystems.AsSpan().CopyTo(_system.Input.PortSystems);
        _system!.Input.InitializeIo();
        int devicesPerPort = previousDevices.Length / previousPorts.Length;
        for (int slot = 0; slot < previousDevices.Length; slot++)
            if (previousDevices[slot] != input.DeviceTypes[slot] || previousPorts[slot / devicesPerPort] != input.PortSystems[slot / devicesPerPort])
                input.ResetDevice(slot);
        for (int physicalPort = 0; physicalPort < previousPorts.Length; physicalPort++)
            if (previousPorts[physicalPort] != input.PortSystems[physicalPort]) input.ResetPortAdapter(physicalPort);
    }
}
