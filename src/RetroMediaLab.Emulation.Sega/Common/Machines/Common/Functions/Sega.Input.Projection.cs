using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Constants;

namespace RetroMediaLab.Emulation.Sega.Common.Machines.Common.Functions;

internal sealed class SegaInputProjection
{
    private MachineConfiguration? _configuration;
    private InputConfiguration _input = new();
    private IReadOnlyList<ControllerBinding> _bindings = [];
    private EmulationInputSnapshot? _previousInput, _previousOutput;
    private readonly Dictionary<int, AxisStates> _axes = new();
    private sealed class AxisStates
    {
        internal EmulationInputAxisState X, Y, RightX, RightY, Wheel;
    }

    internal EmulationInputSnapshot MapInput(EmulationInputSnapshot snapshot, MachineConfiguration configuration)
    {
        if (!ReferenceEquals(_configuration, configuration))
        {
            _configuration = configuration;
            _input = SegaInputTopology.Applies(configuration) ? InputSnapshotFunctions.ProjectPlayers(configuration) : configuration.Input ?? new();
            _bindings = _input.Controllers ?? [];
            if (InputSettingsFunctions.SupportsTerebiStylus(configuration) && _input.MouseBindings is { Count: > 0 })
                _bindings = _bindings.Append(new ControllerBinding(0, PeripheralCategory.SegaTerebiOekaki, Mappings: _input.MouseBindings)).ToArray();
            _axes.Clear();
            _previousInput = null;
        }
        bool noMovement = snapshot.Pointer.DeltaX == 0 && snapshot.Pointer.DeltaY == 0 && snapshot.Pointer.Wheel == 0 && snapshot.Pointer.HorizontalWheel == 0
            && snapshot.Pointers.All(pointer => pointer.DeltaX == 0 && pointer.DeltaY == 0 && pointer.Wheel == 0 && pointer.HorizontalWheel == 0);
        if (noMovement && _previousInput is { } previous && snapshot.Pointer == previous.Pointer
            && snapshot.Keys.SetEquals(previous.Keys) && snapshot.Controllers.SequenceEqual(previous.Controllers)
            && snapshot.Pointers.SequenceEqual(previous.Pointers) && ReferenceEquals(snapshot.HostCharacters, previous.HostCharacters))
            return _previousOutput!;
        var mapped = InputSnapshotFunctions.Apply(snapshot, _input, false, InputSettingsFunctions.SupportsTerebiStylus(configuration));
        var controllers = mapped.Controllers.ToArray();
        foreach (var binding in _bindings)
        {
            if ((uint)binding.Port >= controllers.Length) continue;
            string? prefix = SegaSpecializedInputCommands.Prefix(binding.Peripheral);
            bool relative = binding.Peripheral is PeripheralCategory.SegaMegaMouse or PeripheralCategory.SegaSportsPad
                or PeripheralCategory.SegaSaturnShuttleMouse or PeripheralCategory.SegaDreamcastMouse;
            bool pointing = relative || binding.Peripheral is PeripheralCategory.SegaLightPhaser or PeripheralCategory.SegaMenacer
                or PeripheralCategory.SegaJustifier or PeripheralCategory.SegaPaddleControl or PeripheralCategory.SegaGraphicBoard
                or PeripheralCategory.SegaTerebiOekaki or PeripheralCategory.SegaPico or PeripheralCategory.SegaDreamcastLightGun
                or PeripheralCategory.SegaSaturnVirtuaGun;
            bool analog = binding.Peripheral is PeripheralCategory.SegaSaturnThreeDControlPad or PeripheralCategory.SegaDreamcastController
                or PeripheralCategory.SegaSaturnMissionStick or PeripheralCategory.SegaSaturnArcadeRacer or PeripheralCategory.SegaXe1Ap
                or PeripheralCategory.SegaDreamcastFishingController or PeripheralCategory.SegaDreamcastMaracas or PeripheralCategory.SegaDreamcastTwinStick;
            if (!pointing && !analog) continue;
            if (!_axes.TryGetValue(binding.Port, out var state)) _axes[binding.Port] = state = new();
            var source = EmulationSdk.InputProcessing.ResolveController(binding.DeviceId, snapshot.Controllers, binding.Port);
            string right = prefix is null ? EmulationControllerCommandIds.LeftStickRight : prefix + SegaInputCommandIds.XPositive;
            string left = prefix is null ? EmulationControllerCommandIds.LeftStickLeft : prefix + SegaInputCommandIds.XNegative;
            string down = prefix is null ? EmulationControllerCommandIds.LeftStickDown : prefix + SegaInputCommandIds.YPositive;
            string up = prefix is null ? EmulationControllerCommandIds.LeftStickUp : prefix + SegaInputCommandIds.YNegative;
            bool absolute = binding.Peripheral is PeripheralCategory.SegaLightPhaser or PeripheralCategory.SegaMenacer or PeripheralCategory.SegaJustifier
                or PeripheralCategory.SegaGraphicBoard or PeripheralCategory.SegaTerebiOekaki or PeripheralCategory.SegaPico
                or PeripheralCategory.SegaSaturnVirtuaGun or PeripheralCategory.SegaDreamcastLightGun;
            var mode = relative ? EmulationInputAxisMode.Relative : absolute ? EmulationInputAxisMode.Absolute : EmulationInputAxisMode.Analog;
            int maximum = binding.Peripheral == PeripheralCategory.SegaSportsPad ? Emulators.SegaEmu.Constants.SegaInputCommandValues.TrackballMaximumStep
                : relative ? Emulators.SegaEmu.Constants.SegaInputCommandValues.ByteMaximum : short.MaxValue;
            int sensitivity = Emulators.SegaEmu.Constants.PointerConstants.Percent(configuration.Options?.GetValueOrDefault(Emulators.SegaEmu.Constants.PointerConstants.SpeedKey) ?? string.Empty, 200);
            sensitivity = Emulators.SegaEmu.Constants.PointerConstants.Percent(configuration.Options?.GetValueOrDefault(Emulators.SegaEmu.Constants.PointerConstants.PortKey(binding.Port)) ?? string.Empty, sensitivity);
            short x = EmulationSdk.InputProcessing.MapAxis(binding.Mappings?.GetValueOrDefault(right), binding.Mappings?.GetValueOrDefault(left),
                mode, maximum, sensitivity, ref state.X, snapshot, source, binding.DeadZonePercent);
            short y = EmulationSdk.InputProcessing.MapAxis(binding.Mappings?.GetValueOrDefault(down), binding.Mappings?.GetValueOrDefault(up),
                mode, maximum, sensitivity, ref state.Y, snapshot, source, binding.DeadZonePercent);
            var current = controllers[binding.Port];
            short rightX = EmulationSdk.InputProcessing.MapAxis(binding.Mappings?.GetValueOrDefault(EmulationControllerCommandIds.RightStickRight), binding.Mappings?.GetValueOrDefault(EmulationControllerCommandIds.RightStickLeft),
                EmulationInputAxisMode.Analog, short.MaxValue, sensitivity, ref state.RightX, snapshot, source, binding.DeadZonePercent);
            short rightY = EmulationSdk.InputProcessing.MapAxis(binding.Mappings?.GetValueOrDefault(EmulationControllerCommandIds.RightStickDown), binding.Mappings?.GetValueOrDefault(EmulationControllerCommandIds.RightStickUp),
                EmulationInputAxisMode.Analog, short.MaxValue, sensitivity, ref state.RightY, snapshot, source, binding.DeadZonePercent);
            bool Button(string command) => current.Controls.GetValueOrDefault((prefix ?? string.Empty) + command) > .5f;
            short wheel = binding.Peripheral == PeripheralCategory.SegaDreamcastMouse
                ? EmulationSdk.InputProcessing.MapAxis(binding.Mappings?.GetValueOrDefault(prefix + SegaInputCommandIds.WheelPositive), binding.Mappings?.GetValueOrDefault(prefix + SegaInputCommandIds.WheelNegative),
                    EmulationInputAxisMode.Relative, maximum, 100, ref state.Wheel, snapshot, source, binding.DeadZonePercent) : (short)0;
            var pointer = new EmulationPointerState(relative ? x : 0, relative ? y : 0, wheel,
                prefix is not null ? Button(SegaInputCommandIds.Left) || Button(SegaInputCommandIds.Pen) || Button(SegaInputCommandIds.Trigger) || Button(SegaInputCommandIds.Button1) : (current.Buttons & 1u) != 0,
                prefix is not null ? Button(SegaInputCommandIds.Right) : (current.Buttons & 4u) != 0,
                prefix is not null && Button(SegaInputCommandIds.Middle));
            controllers[binding.Port] = current with
            {
                LeftX = relative ? (short)0 : x, LeftY = relative ? (short)0 : y,
                RightX = rightX, RightY = rightY,
                Pointer = pointing || binding.Peripheral == PeripheralCategory.SegaXe1Ap ? pointer : null
            };
        }
        for (int port = 0; port < controllers.Length; port++)
            controllers[port] = controllers[port] with { DeviceId = string.Empty, AlternateDeviceIds = [] };
        var result = mapped with
        {
            Keys = EmulationSdk.InputProcessing.MapKeyboardAssignments(snapshot, _input.KeyboardBindings
                ?? (_input.KeyboardMappings is null ? null : EmulationSdk.InputProcessing.ToStrings(_input.KeyboardMappings))),
            Pointer = EmulationInputSnapshot.Empty.Pointer, Pointers = [], Controllers = controllers
        };
        _previousInput = noMovement ? snapshot : null;
        _previousOutput = result;
        return result;
    }
}
