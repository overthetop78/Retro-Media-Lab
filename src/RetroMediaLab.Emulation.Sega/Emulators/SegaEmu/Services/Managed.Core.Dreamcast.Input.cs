using System.Diagnostics;
using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

internal sealed partial class ManagedCore
{
    private readonly object _dreamcastVibrationGate = new();
    private readonly object _dreamcastScreenGate = new();
    private EmulationPeripheralScreen[] _dreamcastPeripheralScreens = [];
    internal IReadOnlyList<EmulationPeripheralScreen> DreamcastPeripheralScreens => Volatile.Read(ref _dreamcastPeripheralScreens);

    internal event EventHandler? PeripheralScreensChanged;

    private void PublishDreamcastPeripheralScreen(int port, int slot, EmulationPeripheralScreen? screen)
    {
        lock (_dreamcastScreenGate)
        {
            var remaining = _dreamcastPeripheralScreens.Where(item => item.Port != port || item.Slot != slot);
            Volatile.Write(ref _dreamcastPeripheralScreens, screen is null ? remaining.ToArray() : remaining.Append(screen).ToArray());
        }
        PeripheralScreensChanged?.Invoke(this, EventArgs.Empty);
    }
    private readonly (float Power, long End)[] _dreamcastVibration = new (float, long)[MapleMachine.PortCount];
    private readonly DreamcastMapleKeyboard _dreamcastKeyboard = new();
    private readonly DreamcastMapleMouse[] _dreamcastMice = Enumerable.Range(0, MapleMachine.PortCount)
        .Select(_ => new DreamcastMapleMouse()).ToArray();

    public IReadOnlyList<ControllerFeedbackState> ControllerFeedback
    {
        get
        {
            lock (_dreamcastVibrationGate)
            {
                if (_dreamcast is null)
                    return [];

                List<ControllerFeedbackState>? active = null;
                long now = Stopwatch.GetTimestamp();
                for (int port = 0; port < _dreamcastVibration.Length; port++)
                {
                    var (power, end) = _dreamcastVibration[port];
                    if (power > 0 && end > now)
                        (active ??= []).Add(new(port, EmulationControllerFeedbackCommands.Strong, power));
                }

                return active is null ? [] : active;
            }
        }
    }

    private void SetDreamcastVibration(uint port, float power, float _, uint durationMs)
    {
        if (port >= (uint)_dreamcastVibration.Length)
            return;

        lock (_dreamcastVibrationGate)
            _dreamcastVibration[port] = (Math.Clamp(power, 0, 1),
                Stopwatch.GetTimestamp() + (long)(durationMs * (Stopwatch.Frequency / 1000.0)));
    }

    private void BindDreamcastInput()
    {
        MapleMachine.BindInputRefresh(Ggpo.GetInput);
        MapleMachine.BindHostedPeripherals((type, physicalStorage) => type == MapleDeviceType.SegaVmu
            ? physicalStorage ? new DreamcastMapleLinkVmu(PublishDreamcastPeripheralScreen) : new DreamcastMapleVmu(PublishDreamcastPeripheralScreen)
            : null);
        MapleMachine.BindPeripherals(type => type switch
        {
            MapleDeviceType.SegaController => DreamcastMapleController.Reply,
            MapleDeviceType.Keyboard => _dreamcastKeyboard.Reply,
            MapleDeviceType.Mouse => ReplyDreamcastMouse,
            MapleDeviceType.LightGun => DreamcastMapleLightGun.Reply,
            MapleDeviceType.TwinStick => DreamcastMapleController.ReplyTwinStick,
            MapleDeviceType.AsciiStick => DreamcastMapleController.ReplyAsciiStick,
            MapleDeviceType.MaracasController => DreamcastMapleController.ReplyMaracas,
            MapleDeviceType.FishingController => new DreamcastMapleFishingController().Reply,
            MapleDeviceType.PopnMusicController => DreamcastMapleController.ReplyPopnMusic,
            MapleDeviceType.RacingController => DreamcastMapleController.ReplyRacing,
            MapleDeviceType.DenshaDeGoController => DreamcastMapleController.ReplyDensha,
            MapleDeviceType.SegaControllerXl => DreamcastMapleController.ReplyPanther,
            _ => null
        }, static type => type == MapleDeviceType.LightGun ? DreamcastMapleLightGun.SamplePosition : null,
            static type => type == MapleDeviceType.DreamParaParaController ? DreamcastMapleParaPara.Reply : null,
            type => type switch
            {
                MapleDeviceType.PurupuruPack => new DreamcastMapleVibrationPack(SetDreamcastVibration),
                MapleDeviceType.Microphone => new DreamcastMapleMicrophone(null),
                _ => null
            });
        MapleMachine.BindArcadeSettings(static () =>
            (DreamcastSettings.Naomi.Slave, DreamcastSettings.Naomi.DrivingSimSlave));
    }

    private MapleDeviceType DreamcastPortDevice(int port)
    {
        var binding = _configuration?.Input?.Controllers?.FirstOrDefault(item => item.Port == port);
        return binding?.Peripheral switch
        {
            PeripheralCategory.None => MapleDeviceType.None,
            PeripheralCategory.SegaDreamcastKeyboard => MapleDeviceType.Keyboard,
            PeripheralCategory.SegaDreamcastMouse => MapleDeviceType.Mouse,
            PeripheralCategory.SegaDreamcastLightGun => MapleDeviceType.LightGun,
            PeripheralCategory.SegaDreamcastArcadeStick => MapleDeviceType.AsciiStick,
            PeripheralCategory.SegaDreamcastTwinStick => MapleDeviceType.TwinStick,
            PeripheralCategory.SegaDreamcastMaracas => MapleDeviceType.MaracasController,
            PeripheralCategory.SegaDreamcastFishingController => MapleDeviceType.FishingController,
            PeripheralCategory.SegaDreamcastController => MapleDeviceType.SegaController,
            _ => port == 0 ? MapleDeviceType.SegaController : MapleDeviceType.None
        };
    }

    private MapleDeviceType DreamcastExpansion(int port, int slot) => GetOption(OptionConstants.DreamcastExpansionKey(port, slot)) switch
    {
        OptionConstants.Vmu => MapleDeviceType.SegaVmu,
        OptionConstants.VibrationPack => MapleDeviceType.PurupuruPack,
        _ => MapleDeviceType.None
    };

    private void ConfigureDreamcastPorts()
    {
        const int FishingVibrationSlot = 4;
        Span<MapleDeviceType> expansions = stackalloc MapleDeviceType[MapleMachine.ExpansionSlotCount];
        for (int port = 0; port < MapleMachine.PortCount; port++)
        {
            MapleDeviceType device = DreamcastPortDevice(port);
            expansions.Fill(MapleDeviceType.None);
            switch (device)
            {
                case MapleDeviceType.SegaController:
                case MapleDeviceType.SegaControllerXl:
                    expansions[0] = DreamcastExpansion(port, 0);
                    expansions[1] = DreamcastExpansion(port, 1);
                    break;
                case MapleDeviceType.LightGun:
                case MapleDeviceType.TwinStick:
                case MapleDeviceType.AsciiStick:
                case MapleDeviceType.RacingController:
                    expansions[0] = DreamcastExpansion(port, 0);
                    break;
                case MapleDeviceType.FishingController:
                    expansions[FishingVibrationSlot] = MapleDeviceType.PurupuruPack;
                    break;
            }

            MapleMachine.ConfigurePort(port, device, expansions);
        }
    }

    private void PollDreamcastInput()
    {
        EmulationInputSnapshot input;
        lock (_inputGate)
        {
            input = _pendingInput;
            if (input.Pointer.DeltaX != 0 || input.Pointer.DeltaY != 0 || input.Pointer.Wheel != 0)
                _pendingInput = input with { Pointer = input.Pointer with { DeltaX = 0, DeltaY = 0, Wheel = 0 } };
        }
        Span<byte> keyboardKeys = stackalloc byte[6];
        int keyboardCount = 0;
        byte modifiers = 0;
        foreach (EmulationKey key in input.Keys)
        {
            int usage = DreamcastKeyboardUsage(key);
            if (usage >= 224)
                modifiers |= (byte)(1 << (usage - 224));
            else if (usage != 0 && keyboardCount < keyboardKeys.Length)
                keyboardKeys[keyboardCount++] = (byte)usage;
        }
        _dreamcastKeyboard.SetInput(modifiers, keyboardKeys[..keyboardCount]);
        for (int port = 0; port < MapleMachine.PortCount; port++)
        {
            _dreamcastMice[port].SetInput(input.Pointer);
            EmulationControllerState state = port < input.Controllers.Count
                ? input.Controllers[port] : EmulationControllerState.Empty;
            uint buttons = state.Buttons;
            uint pressed = (buttons & 0xf8) | ((buttons & 1) << 2) | ((buttons & 2) << 9)
                | ((buttons & 0x100) >> 7) | (buttons & 0x200);
            MapleDeviceType device = DreamcastPortDevice(port);
            if (device == MapleDeviceType.TwinStick)
                pressed |= DreamcastTwinStickControls(state);
            else if (device == MapleDeviceType.AsciiStick)
                pressed |= ((buttons & DreamcastArcadeStickConstants.SourceC) != 0 ? DreamcastArcadeStickConstants.ButtonC : 0)
                    | ((buttons & DreamcastArcadeStickConstants.SourceZ) != 0 ? DreamcastArcadeStickConstants.ButtonZ : 0);
            else if (device == MapleDeviceType.MaracasController)
                pressed = DreamcastMaracasButtons(buttons);
            else if (device == MapleDeviceType.LightGun)
            {
                if ((buttons & DreamcastLightGunConstants.SourceReload) != 0) pressed |= DreamcastLightGunConstants.Reload;
                SetDreamcastLightGunPosition(port, state, input.Pointer);
            }
            MapleMachine.SetControllerInput(port, ~pressed, state.LeftX, state.LeftY,
                (ushort)(Math.Max(0, (int)state.LeftTrigger) * 2),
                (ushort)(Math.Max(0, (int)state.RightTrigger) * 2), state.RightX, state.RightY);
            if (device == MapleDeviceType.FishingController)
                SetDreamcastFishingAcceleration(port, state);
        }
    }

    private byte ReplyDreamcastMouse(int player, byte command, Span<byte> response, out int length) =>
        _dreamcastMice[player].Reply(player, command, response, out length);

    internal static int DreamcastKeyboardUsage(EmulationKey key) => key switch
    {
        >= EmulationKey.A and <= EmulationKey.Z => (int)key - (int)EmulationKey.A + 4,
        >= EmulationKey.D1 and <= EmulationKey.D9 => (int)key - (int)EmulationKey.D1 + 30,
        >= EmulationKey.F1 and <= EmulationKey.F10 => (int)key - (int)EmulationKey.F1 + 58,
        EmulationKey.D0 => 39, EmulationKey.Return => 40, EmulationKey.Escape => 41,
        EmulationKey.Backspace => 42, EmulationKey.Tab => 43, EmulationKey.Space => 44,
        EmulationKey.Minus => 45, EmulationKey.Equals => 46, EmulationKey.LeftBracket => 47,
        EmulationKey.RightBracket => 48, EmulationKey.Backslash => 49, EmulationKey.Semicolon => 51,
        EmulationKey.Quote => 52, EmulationKey.Backquote => 53, EmulationKey.Comma => 54,
        EmulationKey.Period => 55, EmulationKey.Slash => 56, EmulationKey.CapsLock => 57,
        EmulationKey.F11 => 68, EmulationKey.F12 => 69, EmulationKey.Insert => 73,
        EmulationKey.Home => 74, EmulationKey.PageUp => 75, EmulationKey.Delete => 76,
        EmulationKey.End => 77, EmulationKey.PageDown => 78, EmulationKey.Right => 79,
        EmulationKey.Left => 80, EmulationKey.Down => 81, EmulationKey.Up => 82,
        EmulationKey.LeftControl => 224, EmulationKey.LeftShift => 225, EmulationKey.LeftAlt => 226,
        EmulationKey.LeftWindows => 227, EmulationKey.RightControl => 228, EmulationKey.RightShift => 229,
        EmulationKey.RightAlt => 230, EmulationKey.RightWindows => 231,
        _ => 0
    };
}
