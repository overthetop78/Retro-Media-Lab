using System.Diagnostics;
using System.IO;
using System.Net;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Dreamcast;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Chips.Video.NEC.PowerVr2.Direct3D11;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using NetworkMode = RetroMediaLab.Network.EmulationNetworks.ConnectionMode;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

internal sealed partial class ManagedCore
{
    private DreamcastEmulator? _dreamcast;
    private DreamcastVideoOutput? _dreamcastVideo;
    private static int _dreamcastInUse;
    private int _dreamcastAudioSamples;
    private nint _dreamcastFaultHandler;
    private readonly object _dreamcastVibrationGate = new();
    private readonly object _dreamcastScreenGate = new();
    private EmulationPeripheralScreen[] _dreamcastPeripheralScreens = [];
    internal IReadOnlyList<EmulationPeripheralScreen> DreamcastPeripheralScreens => Volatile.Read(ref _dreamcastPeripheralScreens);

    private void PublishDreamcastPeripheralScreen(int port, int slot, EmulationPeripheralScreen? screen)
    {
        lock (_dreamcastScreenGate)
        {
            var remaining = _dreamcastPeripheralScreens.Where(item => item.Port != port || item.Slot != slot);
            Volatile.Write(ref _dreamcastPeripheralScreens, screen is null ? remaining.ToArray() : remaining.Append(screen).ToArray());
        }
    }
    private readonly (float Power, long End)[] _dreamcastVibration = new (float, long)[MapleMachine.PortCount];
    private readonly DreamcastMapleKeyboard _dreamcastKeyboard = new();
    private readonly DreamcastMapleMouse[] _dreamcastMice = Enumerable.Range(0, MapleMachine.PortCount)
        .Select(_ => new DreamcastMapleMouse()).ToArray();

    internal bool DreamcastUseDynarec { get; set; } = true;

    private bool IsDreamcast => _configuration?.Model == ModelConstants.Dreamcast;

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

    private static bool IsDreamcastDisc(string path) =>
        StorageSettingsFunctionsConstants.DreamcastDiscExtensions.Contains(Path.GetExtension(path));

    private string? DreamcastDiscPath => !_ejected && _diskIndex >= 0 ? _disks[_diskIndex] : null;

    private void StartDreamcast()
    {
        if (Interlocked.CompareExchange(ref _dreamcastInUse, 1, 0) != 0)
            throw new InvalidOperationException(ErrorMessages.CoreNotInitialized());

        bool ready = false;
        try
        {
            DreamcastEmulator machine = DreamcastEmulator.Instance;
            _dreamcast = machine;
            DreamcastDiscDrive.PrecacheEnabled = () => GetOption(OptionConstants.CdPrecache) == EmulationSettingConstants.Enabled;
            Sh4Machine.BindContent(static () =>
                (DreamcastSettings.Content.Path, DreamcastSettings.Content.GameId, DreamcastSettings.Content.FileName));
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
            PvrConfiguration.BindFrameSynchronization(Ggpo.Active, Ggpo.EndOfFrame);
            DreamcastOptions.DCNetServer.Configure(GetOption(OptionConstants.DcNetServer));
            string bba = GetOption(OptionConstants.EmulateBba);
            DreamcastOptions.EmulateBba.Configure(bba == EmulationSettingConstants.Enabled || bool.TryParse(bba, out bool enabled) && enabled);
            DreamcastOptions.UseDCNet.Configure(GetOption(OptionConstants.UseDcNet) != EmulationSettingConstants.Disabled);
            IPAddress.TryParse(GetOption(OptionConstants.DcNetInterface), out var localAddress);
            string modeValue = GetOption(OptionConstants.DreamcastNetworkMode);
            bool tunnelsUdp = DreamcastOptions.EmulateBba.Value && modeValue == OptionConstants.UdpTunnelMode;
            NetworkMode? mode = null;
            if (tunnelsUdp)
                mode = NetworkMode.Tunnel;
            else if (DreamcastOptions.EmulateBba.Value && !string.IsNullOrWhiteSpace(modeValue))
            {
                if (!Enum.TryParse(modeValue, out NetworkMode selectedMode) || !Enum.IsDefined(selectedMode))
                    throw new ArgumentException("Invalid Dreamcast Ethernet mode.", nameof(modeValue));
                mode = selectedMode;
            }
            string ethernetSwitch = GetOption(OptionConstants.DreamcastEthernetSwitch);
            if (mode is not (null or NetworkMode.Disconnected) && string.IsNullOrWhiteSpace(ethernetSwitch))
                throw new InvalidOperationException("The selected Ethernet mode requires a switch.");
            DreamcastNetwork.ConfigureDcNet(machine.SetNetworkState, () => DreamcastOptions.DCNetServer.Value,
                localAddress,
                GetOption(OptionConstants.DreamcastMacAddress), ethernetSwitch,
                DreamcastOptions.EmulateBba.Value, mode);
            string bridgeAdapter = GetOption(OptionConstants.DreamcastBridgeAdapter);
            string tcpPeer = GetOption(OptionConstants.DreamcastTcpPeer);
            string tcpListen = GetOption(OptionConstants.DreamcastTcpListen);
            bool connectsTcp = !tunnelsUdp && (mode is null or NetworkMode.Tunnel) && !string.IsNullOrWhiteSpace(tcpPeer);
            bool listensTcp = !tunnelsUdp && (mode is null or NetworkMode.Tunnel) && !string.IsNullOrWhiteSpace(tcpListen);
            bool bridgesLan = mode == NetworkMode.Bridge || mode is null && !string.IsNullOrWhiteSpace(bridgeAdapter);
            if (mode == NetworkMode.Tunnel && !tunnelsUdp && !connectsTcp && !listensTcp)
                throw new InvalidOperationException("The TCP tunnel requires an address.");
            string gateway = GetOption(OptionConstants.DreamcastGateway);
            if (mode == NetworkMode.Nat && string.IsNullOrWhiteSpace(gateway))
                throw new InvalidOperationException("NAT requires an IPv4 gateway.");
            if (tunnelsUdp)
                DreamcastNetwork.ConfigureUdpTunnel(GetOption(OptionConstants.DreamcastUdpLocal),
                    GetOption(OptionConstants.DreamcastUdpPeer), _lifetime.Token);
            else if (DreamcastOptions.EmulateBba.Value && (connectsTcp || listensTcp))
            {
                if (bridgesLan || connectsTcp && listensTcp)
                    throw new InvalidOperationException("Choose one Ethernet uplink per switch.");
                if (connectsTcp)
                    DreamcastNetwork.ConfigureTcpTunnel(tcpPeer, _lifetime.Token);
                else
                    DreamcastNetwork.ConfigureTcpListener(tcpListen, _lifetime.Token);
            }
            else if (DreamcastOptions.EmulateBba.Value && bridgesLan)
                DreamcastNetwork.ConfigureBridge(bridgeAdapter, GetOption(OptionConstants.DreamcastBridgeIpv4),
                    GetOption(OptionConstants.DreamcastBridgeGateway),
                    GetOption(OptionConstants.DreamcastBridgeDhcp) == EmulationSettingConstants.Enabled);
            DreamcastHostStorage.Configure(_systemDirectory, _contentDirectory, _saveDirectory);
            bool useDynarec = DreamcastUseDynarec && GetOption(OptionConstants.DreamcastCpu) != OptionConstants.Interpreter;
            DreamcastOptions.DynarecEnabled.Configure(useDynarec);
            AicaMachine.ConfigureArm7(GetOption(OptionConstants.DreamcastArm7) != OptionConstants.Interpreter);
            string dspMode = GetOption(OptionConstants.DreamcastDsp);
            AicaMachine.ConfigureDsp(dspMode is OptionConstants.Interpreter or OptionConstants.Dynarec,
                dspMode == OptionConstants.Dynarec);
            DreamcastOptions.ThreadedRendering.Configure(false);
            DreamcastOptions.VblankPacing.Configure(true);
            DreamcastHost.RequestShutdown = _lifetime.Cancel;
            AicaAudioOutput.Bind(CollectDreamcastAudio);
            ConfigureDreamcastPorts();
            _dreamcast.LoadGame(DreamcastDiscPath);
            DreamcastNetwork.WriteBridgeIpv4();
            if (DreamcastOptions.EmulateBba.Value && mode != NetworkMode.Disconnected && !connectsTcp && !listensTcp && !bridgesLan && !tunnelsUdp)
                DreamcastNetwork.ConfigureIpv4(GetOption(OptionConstants.DreamcastDhcpServer), GetOption(OptionConstants.DreamcastDhcpFirst),
                    GetOption(OptionConstants.DreamcastDhcpLast), GetOption(OptionConstants.DreamcastDnsServer), mode == NetworkMode.Internal ? string.Empty : gateway,
                    mode == NetworkMode.Internal ? string.Empty : GetOption(OptionConstants.DreamcastNatForwards), localAddress,
                    DreamcastDiscPath is null ? null : DreamcastSettings.Content.GameId, GetOption(OptionConstants.DreamcastDhcpReservations));
            if (OperatingSystem.IsWindows() && useDynarec)
                _dreamcastFaultHandler = Sh4Machine.InstallWindowsFaultHandler();
            _dreamcastVideo = new DreamcastVideoOutput();
            if (!Enum.TryParse(GetOption(OptionConstants.DreamcastRenderer), out PvrFrameBackend renderer)
                || !Enum.IsDefined(renderer))
                renderer = PvrFrameBackend.Direct3D11;
            if (GetOption(OptionConstants.DreamcastOit) == EmulationSettingConstants.Enabled)
                renderer = renderer switch
                {
                    PvrFrameBackend.Direct3D11 => PvrFrameBackend.Direct3D11Oit,
                    PvrFrameBackend.OpenGl => PvrFrameBackend.OpenGlOit,
                    PvrFrameBackend.Vulkan => PvrFrameBackend.VulkanOit,
                    _ => renderer
                };
            else if (_configuration?.Options?.GetValueOrDefault(OptionConstants.DreamcastOitKey) == EmulationSettingConstants.Disabled)
                renderer = renderer switch
                {
                    PvrFrameBackend.Direct3D11Oit => PvrFrameBackend.Direct3D11,
                    PvrFrameBackend.OpenGlOit => PvrFrameBackend.OpenGl,
                    PvrFrameBackend.VulkanOit => PvrFrameBackend.Vulkan,
                    _ => renderer
                };
            _dreamcastVideo.Initialize(renderer);
            _dreamcast.Start();
            ready = true;
        }
        finally
        {
            if (!ready)
                DisposeDreamcast();
        }
    }

    private void ResetDreamcast(bool hard)
    {
        DreamcastEmulator machine = _dreamcast!;
        machine.Stop();
        if (hard)
        {
            machine.UnloadGame();
            machine.LoadGame(DreamcastDiscPath);
            DreamcastNetwork.WriteBridgeIpv4();
            DreamcastNetwork.UpdateForwardProfile(DreamcastDiscPath is null ? null : DreamcastSettings.Content.GameId);
        }
        else
        {
            machine.Reset(false);
            machine.RestartCpu();
        }
        LatestVideoFrame = null;
        machine.Start();
    }

    private void ChangeDreamcastDisc(string? path)
    {
        if (path is null)
            _dreamcast!.OpenGdRom();
        else if (IsDreamcastDisc(path))
            _dreamcast!.InsertGdRom(path);
        else
            throw new InvalidDataException(ErrorMessages.ContentRefused());
        DreamcastNetwork.UpdateForwardProfile(path is null ? null : DreamcastSettings.Content.GameId);
    }

    private void DisposeDreamcast()
    {
        DreamcastEmulator? machine = _dreamcast;
        if (machine is null)
            return;
        _dreamcast = null;
        try
        {
            machine.Term();
        }
        finally
        {
            try
            {
                _dreamcastVideo?.Dispose();
            }
            finally
            {
                _dreamcastVideo = null;
                DreamcastDiscDrive.PrecacheEnabled = null;
                DreamcastHost.RequestShutdown = null;
                AicaAudioOutput.Bind(null);
                AicaMachine.ConfigureArm7(true);
                AicaMachine.ConfigureDsp(false, true);
                Sh4Machine.BindContent(null);
                MapleMachine.BindInputRefresh(null);
                MapleMachine.BindHostedPeripherals(null);
                lock (_dreamcastVibrationGate)
                    Array.Clear(_dreamcastVibration);
                MapleMachine.BindPeripherals(null);
                MapleMachine.BindArcadeSettings(null);
                PvrConfiguration.BindFrameSynchronization(null, null);
                try
                {
                    DreamcastNetwork.Release();
                }
                finally
                {
                    try
                    {
                        if (_dreamcastFaultHandler != 0)
                            Sh4Machine.UninstallWindowsFaultHandler(_dreamcastFaultHandler);
                    }
                    finally
                    {
                        _dreamcastFaultHandler = 0;
                        Volatile.Write(ref _dreamcastInUse, 0);
                    }
                }
            }
        }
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
                    if (expansions[0] == MapleDeviceType.SegaVmu && expansions[1] == MapleDeviceType.SegaVmu)
                        expansions[1] = MapleDeviceType.None;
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
            MapleMachine.SetControllerInput(port, ~pressed, state.LeftX, state.LeftY,
                (ushort)(Math.Max(0, (int)state.LeftTrigger) * 2),
                (ushort)(Math.Max(0, (int)state.RightTrigger) * 2), state.RightX, state.RightY);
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

    private int ExecuteDreamcastFrame(DreamcastEmulator machine)
    {
        PollDreamcastInput();
        DreamcastNetwork.Poll();
        _dreamcastAudioSamples = 0;
        machine.Render();
        return _dreamcastAudioSamples / 2;
    }

    private void CollectDreamcastAudio(ReadOnlySpan<short> samples)
    {
        int sampleCount = Math.Min(samples.Length, _samples.Length - _dreamcastAudioSamples);
        samples[..sampleCount].CopyTo(_samples.AsSpan(_dreamcastAudioSamples));
        _dreamcastAudioSamples += sampleCount;
    }

    private void PublishDreamcastVideo()
    {
        if (_dreamcastVideo?.Capture(_sequence, _timestamp) is { } frame)
            LatestVideoFrame = frame;
    }
}
