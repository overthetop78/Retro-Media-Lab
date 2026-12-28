using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Modem;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using RetroMediaLab.Emulation.Constants;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
internal static class OptionConstants
{
    internal const string Z80Cpu = "z80_cpu";
    internal const string Main68000 = "main_68000";
    internal const string Sub68000 = "sub_68000";
    internal const string Sh2 = "32x_sh2";
    internal const string Sub68000Key = OptionPrefix + Sub68000;
    internal const string Sh2Key = OptionPrefix + Sh2;
    internal const string SaturnSoundCpu = "saturn_sound_cpu";
    internal const string SaturnCpu = "saturn_cpu";
    internal const string SaturnCpuThreads = "saturn_cpu_threads";
    internal const string ThirtyTwoXCpuThreads = "32x_cpu_threads";
    internal const string MegaCdSubCpuThread = "megacd_sub_cpu_thread";
    internal const string DreamcastRenderer = "dreamcast_renderer";
    internal const string DreamcastRendererKey = OptionPrefix + DreamcastRenderer;
    internal const string DreamcastOit = "dreamcast_oit";
    internal const string DreamcastOitKey = OptionPrefix + DreamcastOit;
    private const string DreamcastOitLabel = "Emulation.Option.segaemu.DreamcastOit";
    internal const string DreamcastThreadedRendering = "dreamcast_threaded_rendering";
    internal const string DreamcastThreadedRenderingKey = OptionPrefix + DreamcastThreadedRendering;
    private const string DreamcastThreadedRenderingLabel = "Emulation.Option.flycast.reicast_threaded_rendering";
    internal const string DreamcastCpu = "dreamcast_cpu";
    internal const string DreamcastCpuCycleRatio = "dreamcast_cpu_cycle_ratio";
    internal const string DreamcastCpuCycleRatioKey = OptionPrefix + DreamcastCpuCycleRatio;
    private const string DreamcastCpuCycleRatioLabel = "Emulation.Option.segaemu.DreamcastCpuCycleRatio";
    private const string DreamcastCpuCycleRatioHelp = DreamcastCpuCycleRatioLabel + ".Description";

    internal const string DreamcastArm7 = "dreamcast_arm7";
    private const string Arm7Label = "Emulation.Option.segaemu.DreamcastArm7";
    internal const string DreamcastDsp = "dreamcast_dsp";
    internal const string DreamcastDspKey = OptionPrefix + DreamcastDsp;
    internal const string AudioFilterKey = OptionPrefix + "audio_filter";
    private const string AicaDspLabel = "Emulation.Option.segaemu.DreamcastAicaDsp";
    private const string DisabledResource = "Emulation.Value.Disabled";
    internal const string Interpreter = "interpreter";
    internal const string Dynarec = "dynarec";
    internal const string ScuDsp = "scu_dsp";
    private const string ScuDspLabel = "Emulation.Sega.Scu.Dsp";
    internal const string DreamcastModemRevision = "dreamcast_modem_revision";
    internal const string DreamcastModemRevisionKey = OptionPrefix + DreamcastModemRevision;
    internal const string EmulateBba = "emulate_bba";
    internal const string EmulateBbaKey = OptionPrefix + EmulateBba;
    internal const string UseDcNet = "dcnet";
    internal const string UseDcNetKey = OptionPrefix + UseDcNet;
    internal const string DcNetServer = "dcnet_server";
    internal const string DcNetInterface = "dcnet_interface";
    internal const string DreamcastMacAddress = "dreamcast_mac_address";
    internal const string DreamcastEthernetSwitch = "dreamcast_ethernet_switch";
    internal const string DreamcastNetworkMode = "dreamcast_network_mode";
    internal const string DreamcastNetworkModeKey = OptionPrefix + DreamcastNetworkMode;
    internal const string DreamcastEthernetSwitchKey = OptionPrefix + DreamcastEthernetSwitch;
    internal const string DreamcastBridgeAdapter = "dreamcast_bridge_adapter";
    internal const string DreamcastBridgeAdapterKey = OptionPrefix + DreamcastBridgeAdapter;
    internal const string BridgeLabel = "Emulation.Network.Value.Bridge";
    internal const string DreamcastBridgeDhcp = "dreamcast_bridge_dhcp";
    internal const string DreamcastBridgeDhcpKey = OptionPrefix + DreamcastBridgeDhcp;
    internal const string BridgeDhcpLabel = "Emulation.Network.BridgeDhcp";
    internal const string DreamcastBridgeIpv4 = "dreamcast_bridge_ipv4";
    internal const string DreamcastBridgeIpv4Key = OptionPrefix + DreamcastBridgeIpv4;
    internal const string BridgeIpv4Label = "Emulation.Network.StaticIpv4";
    internal const string DreamcastBridgeGateway = "dreamcast_bridge_gateway";
    internal const string DreamcastBridgeGatewayKey = OptionPrefix + DreamcastBridgeGateway;
    internal const string DreamcastTcpPeer = "dreamcast_tcp_peer";
    internal const string DreamcastTcpPeerKey = OptionPrefix + DreamcastTcpPeer;
    internal const string TcpPeerLabel = "Emulation.Network.TcpPeer";
    internal const string DreamcastTcpListen = "dreamcast_tcp_listen";
    internal const string DreamcastTcpListenKey = OptionPrefix + DreamcastTcpListen;
    internal const string TcpListenLabel = "Emulation.Network.TcpListen";
    internal const string UdpTunnelMode = "TunnelUdp";
    internal const string DreamcastUdpLocal = "dreamcast_udp_local";
    internal const string DreamcastUdpLocalKey = OptionPrefix + DreamcastUdpLocal;
    internal const string DreamcastUdpPeer = "dreamcast_udp_peer";
    internal const string DreamcastUdpPeerKey = OptionPrefix + DreamcastUdpPeer;
    internal const string UdpLocalLabel = "Emulation.Network.UdpLocal";
    internal const string UdpPeerLabel = "Emulation.Network.UdpPeer";
    internal const string DreamcastDhcpServer = "dreamcast_dhcp_server";
    internal const string DreamcastDhcpFirst = "dreamcast_dhcp_first";
    internal const string DreamcastDhcpLast = "dreamcast_dhcp_last";
    internal const string DreamcastDhcpReservations = "dreamcast_dhcp_reservations";
    internal const string DreamcastDhcpReservationsKey = OptionPrefix + DreamcastDhcpReservations;
    internal const string DhcpReservationsLabel = "Emulation.Network.DhcpReservations";
    internal const string DhcpReservationsSyntax = "Emulation.Network.DhcpReservations.Help";
    internal const string DreamcastDnsServer = "dreamcast_dns_server";
    internal const string DreamcastDnsServerKey = OptionPrefix + DreamcastDnsServer;
    internal const string DnsServerLabel = "Emulation.Network.DnsServer";
    internal const string DreamcastGateway = "dreamcast_gateway";
    internal const string DreamcastGatewayKey = OptionPrefix + DreamcastGateway;
    internal const string DreamcastNatForwards = "dreamcast_nat_forwards";
    internal const string DreamcastNatForwardsKey = OptionPrefix + DreamcastNatForwards;
    internal const string NatForwardsLabel = "Emulation.Network.NatForwards";
    internal const string NatForwardsSyntax = "Emulation.Network.NatForwards.Help";
    internal const string DreamcastDhcpServerKey = OptionPrefix + DreamcastDhcpServer;
    internal const string DreamcastDhcpFirstKey = OptionPrefix + DreamcastDhcpFirst;
    internal const string DreamcastDhcpLastKey = OptionPrefix + DreamcastDhcpLast;
    internal const string DhcpServerLabel = "Emulation.Network.DhcpSubnet";
    internal const string DhcpFirstLabel = "Emulation.Network.DhcpFirst";
    internal const string DhcpLastLabel = "Emulation.Network.DhcpLast";
    internal const string DreamcastMacAddressKey = OptionPrefix + DreamcastMacAddress;
    internal const string DcNetInterfaceKey = OptionPrefix + DcNetInterface;
    internal const string DcNetServerKey = OptionPrefix + DcNetServer;
    internal const string DcNetServerLabel = "Emulation.Network.DcNetServer";
    internal const string NetworkTransportHelp = "Emulation.Network.Transport.Help";
    internal const string Vmu = "VMU";
    internal const string VibrationPack = "Purupuru";
    internal const string NoExpansion = "None";
    private const string OptionPrefix = "segaemu_";
    internal const string CdPrecache = "cd_precache";
    internal const string CdPrecacheKey = OptionPrefix + CdPrecache;
    private const string ExpansionResourcePrefix = "Emulation.Option.flycast.reicast_device_";
    private const string BbaResource = "Emulation.Option.flycast.reicast_emulate_bba";
    private const string DcNetResource = "Emulation.Option.flycast.reicast_dcnet";
    private const string InterpreterLabel = "Interpreter";
    private const string DynarecLabel = "Dynarec";
    private const string RenderingResource = "Emulation.Video.Settings.Rendering";
    private const string Direct3D11Label = "Direct3D 11";
    private const string OpenGlLabel = "OpenGL";
    private static readonly IReadOnlySet<string> DreamcastMachines = new HashSet<string>(StringComparer.Ordinal) { ModelConstants.Dreamcast };

    internal static bool HasDreamcastNetworkHelp(string key) =>
        key is OptionPrefix + EmulateBba or OptionPrefix + UseDcNet;

    internal static bool IsLegacyVideoOption(string key) => key is
        OptionPrefix + "vdp_mode" or OptionPrefix + "aspect_ratio" or OptionPrefix + "overscan"
        or OptionPrefix + "left_border" or OptionPrefix + "render" or OptionPrefix + "frameskip"
        or OptionPrefix + "frameskip_threshold" or OptionPrefix + "no_sprite_limit" or OptionPrefix + "blargg_ntsc_filter";

    private static CoreOptionValue[] DcNetInterfaces() =>
    [
        new(string.Empty, "Automatic"),
        .. NetworkInterface.GetAllNetworkInterfaces()
            .Where(adapter => adapter.OperationalStatus == OperationalStatus.Up
                && adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .SelectMany(adapter => adapter.GetIPProperties().UnicastAddresses
                .Where(entry => entry.Address.AddressFamily == AddressFamily.InterNetwork)
                .Select(entry => new CoreOptionValue(entry.Address.ToString(), $"{adapter.Name} ({entry.Address})")))
            .DistinctBy(choice => choice.Value)
    ];

    internal static string DreamcastExpansionKey(int port, int slot) => $"dreamcast_port{port + 1}_slot{slot + 1}";

    private static readonly IReadOnlyList<string> FirstExpansionControllers =
    [
        nameof(PeripheralCategory.SegaDreamcastController), nameof(PeripheralCategory.SegaDreamcastLightGun),
        nameof(PeripheralCategory.SegaDreamcastArcadeStick), nameof(PeripheralCategory.SegaDreamcastTwinStick)
    ];

    private static readonly IReadOnlyList<string> SecondExpansionControllers = [nameof(PeripheralCategory.SegaDreamcastController)];

    internal static EmulationSettingsField PlaceDreamcastExpansion(EmulationSettingsField field)
    {
        if (!field.Id.StartsWith(OptionPrefix + "dreamcast_port", StringComparison.Ordinal))
            return field;

        for (int port = 0; port < 4; port++)
        {
            for (int slot = 0; slot < 2; slot++)
            {
                if (field.Id == OptionPrefix + DreamcastExpansionKey(port, slot))
                {
                    return field with
                    {
                        ControllerPortNumber = port + 1,
                        AppliesToControllerIds = slot == 0 ? FirstExpansionControllers : SecondExpansionControllers,
                        RefreshSettingsOnChange = true
                    };
                }
            }
        }
        return field;
    }

    private static IEnumerable<CoreOption> DreamcastExpansionOptions()
    {
        for (int port = 0; port < 4; port++)
        {
            for (int slot = 0; slot < 2; slot++)
            {
                string resource = $"{ExpansionResourcePrefix}port{port + 1}_slot{slot + 1}";
                yield return new(OptionPrefix + DreamcastExpansionKey(port, slot), resource,
                    resource + ".Description", null, NoExpansion, NoExpansion,
                    [new(NoExpansion, resource + ".Value." + NoExpansion), new(Vmu, resource + ".Value." + Vmu),
                     new(VibrationPack, resource + ".Value." + VibrationPack)],
                    Tab: EmulationMachineTab.Controllers, RequiresRestart: true, MachineIds: DreamcastMachines);
            }
        }
    }

    internal static IReadOnlyList<CoreOption> All { get; } = [
        ..PointerConstants.Options,
        ..DreamcastExpansionOptions(),
        new(OptionPrefix + DreamcastCpu, SettingsDescriptionFunctionsConstants.ResourceCpuProcessor, null, null, Dynarec, Dynarec,
            [new(Interpreter, InterpreterLabel), new(Dynarec, DynarecLabel)],
            Tab: EmulationMachineTab.Cpu, RequiresRestart: true, MachineIds: DreamcastMachines),
        new(DreamcastCpuCycleRatioKey, DreamcastCpuCycleRatioLabel, DreamcastCpuCycleRatioHelp, null, "8", "8",
            [new("1", string.Empty, InvariantDisplayValue: "1"), new("2", string.Empty, InvariantDisplayValue: "2"),
             new("4", string.Empty, InvariantDisplayValue: "4"), new("8", string.Empty, InvariantDisplayValue: "8"),
             new("16", string.Empty, InvariantDisplayValue: "16"), new("32", string.Empty, InvariantDisplayValue: "32")],
            Tab: EmulationMachineTab.Cpu, RequiresRestart: true, MachineIds: DreamcastMachines),
        new(OptionPrefix + DreamcastArm7, Arm7Label, null, null, Dynarec, Dynarec,
            [new(Interpreter, InterpreterLabel), new(Dynarec, DynarecLabel)],
            Tab: EmulationMachineTab.Cpu, RequiresRestart: true, MachineIds: DreamcastMachines),
        new(DreamcastDspKey, AicaDspLabel, null, null, Interpreter, Interpreter,
            [new(EmulationSettingConstants.Disabled, DisabledResource), new(Interpreter, InterpreterLabel), new(Dynarec, DynarecLabel)],
            Tab: EmulationMachineTab.Audio, RequiresRestart: true, MachineIds: DreamcastMachines),
        new(DreamcastModemRevisionKey, DreamcastModemRevisions.SelectionResource, null, null,
            DreamcastModemRevisions.R678518Id, DreamcastModemRevisions.R678518Id, DreamcastModemRevisions.Choices,
            RequiresRestart: true, Tab: EmulationMachineTab.Ethernet, MachineIds: DreamcastMachines),
        new(OptionPrefix + EmulateBba, BbaResource,
            BbaResource + ".Description", null, EmulationSettingConstants.Disabled, EmulationSettingConstants.Disabled,
            [new(EmulationSettingConstants.Disabled, BbaResource + ".Value." + EmulationSettingConstants.Disabled),
             new(EmulationSettingConstants.Enabled, BbaResource + ".Value." + EmulationSettingConstants.Enabled)],
            Tab: EmulationMachineTab.Ethernet, RequiresRestart: true, MachineIds: DreamcastMachines),
        new(OptionPrefix + UseDcNet, DcNetResource,
            DcNetResource + ".Description", null, EmulationSettingConstants.Enabled, EmulationSettingConstants.Enabled,
            [new(EmulationSettingConstants.Disabled, DcNetResource + ".Value." + EmulationSettingConstants.Disabled),
             new(EmulationSettingConstants.Enabled, DcNetResource + ".Value." + EmulationSettingConstants.Enabled)],
            Tab: EmulationMachineTab.Ethernet, RequiresRestart: true, MachineIds: DreamcastMachines),
        new(DcNetInterfaceKey, "Emulation.Network.Interface", null, null, string.Empty, string.Empty,
            DcNetInterfaces(), Tab: EmulationMachineTab.Ethernet, RequiresRestart: true, MachineIds: DreamcastMachines),
        new(
            DreamcastRendererKey,
            RenderingResource,
            null, null, nameof(PvrFrameBackend.Direct3D11), nameof(PvrFrameBackend.Direct3D11),
            [
                new(nameof(PvrFrameBackend.Direct3D11), Direct3D11Label),
                new(nameof(PvrFrameBackend.OpenGl), OpenGlLabel),
                new(nameof(PvrFrameBackend.Vulkan), nameof(PvrFrameBackend.Vulkan))
            ],
            Tab: EmulationMachineTab.Video,
            IsVisible: OperatingSystem.IsWindows(),
            RequiresRestart: true,
            MachineIds: DreamcastMachines
        ),
        new(DreamcastThreadedRenderingKey, DreamcastThreadedRenderingLabel, null, null,
            EmulationSettingConstants.Disabled, EmulationSettingConstants.Disabled,
            [new(EmulationSettingConstants.Disabled, DisabledResource), new(EmulationSettingConstants.Enabled, "Emulation.Value.Enabled")],
            Tab: EmulationMachineTab.Video, RequiresRestart: true, MachineIds: DreamcastMachines),
        new(DreamcastOitKey, DreamcastOitLabel, null, null, EmulationSettingConstants.Disabled, EmulationSettingConstants.Disabled,
            [new(EmulationSettingConstants.Disabled, DisabledResource), new(EmulationSettingConstants.Enabled, "Emulation.Value.Enabled")],
            Tab: EmulationMachineTab.Video, RequiresRestart: true, MachineIds: DreamcastMachines),
        new(
            OptionPrefix + SaturnSoundCpu,
            SettingsDescriptionFunctionsConstants.ResourceCpuProcessor,
            null, null, Interpreter, Interpreter,
            [new(Interpreter, InterpreterLabel), new(Dynarec, DynarecLabel)],
            Tab: EmulationMachineTab.Audio, RequiresRestart: true,
            MachineIds: new HashSet<string>(StringComparer.Ordinal) { ModelConstants.Saturn }),
        new(
            "segaemu_scsp_dsp", "Emulation.Sega.Audio.Dsp", null, null,
            Interpreter, Interpreter,
            [new(Interpreter, InterpreterLabel), new(Dynarec, DynarecLabel)],
            Tab: EmulationMachineTab.Audio, RequiresRestart: true,
            MachineIds: new HashSet<string>(StringComparer.Ordinal) { ModelConstants.Saturn }),
        new(OptionPrefix + Z80Cpu, "Emulation.Option.segaemu.Z80Cpu", null, null,
            Interpreter, Interpreter,
            [new(Interpreter, InterpreterLabel), new(Dynarec, DynarecLabel)],
            Tab: EmulationMachineTab.Cpu, RequiresRestart: true, MachineIds: OptionMachineConstants.Z80),
        new(OptionPrefix + Main68000, "Emulation.Option.segaemu.Main68000", null, null,
            Interpreter, Interpreter,
            [new(Interpreter, InterpreterLabel), new(Dynarec, DynarecLabel)],
            Tab: EmulationMachineTab.Cpu, RequiresRestart: true, MachineIds: OptionMachineConstants.Main68000),
        new(Sub68000Key, "Emulation.Option.segaemu.Sub68000", null, null,
            Interpreter, Interpreter,
            [new(Interpreter, InterpreterLabel), new(Dynarec, DynarecLabel)],
            Tab: EmulationMachineTab.Cpu, RequiresRestart: true, MachineIds: OptionMachineConstants.MegaDriveAndCd),
        new(Sh2Key, "Emulation.Option.segaemu.Sh2", null, null,
            Interpreter, Interpreter,
            [new(Interpreter, InterpreterLabel), new(Dynarec, DynarecLabel)],
            Tab: EmulationMachineTab.Cpu, RequiresRestart: true, MachineIds: OptionMachineConstants.MegaDriveAndCd),
        new(OptionPrefix + SvpCpu, SettingsDescriptionFunctionsConstants.ResourceCpuProcessor, null, null,
            Interpreter, Interpreter,
            [new(Interpreter, InterpreterLabel), new(Dynarec, DynarecLabel)],
            Tab: EmulationMachineTab.Cpu, RequiresRestart: true, MachineIds: OptionMachineConstants.MegaDrive),
        new(
            OptionPrefix + SaturnCpu,
            SettingsDescriptionFunctionsConstants.ResourceCpuProcessor,
            null, null, Interpreter, Interpreter,
            [new(Interpreter, InterpreterLabel), new(Dynarec, DynarecLabel)],
            Tab: EmulationMachineTab.Cpu, RequiresRestart: true,
            MachineIds: new HashSet<string>(StringComparer.Ordinal) { ModelConstants.Saturn }),
        new(OptionPrefix + SaturnCpuThreads, "Emulation.Option.segaemu.CpuMultithreading", null, null,
            EmulationSettingConstants.Disabled, EmulationSettingConstants.Disabled,
            [new(EmulationSettingConstants.Disabled, DisabledResource),
             new(EmulationSettingConstants.Enabled, "Emulation.Value.Enabled")],
            Tab: EmulationMachineTab.Cpu, RequiresRestart: true,
            MachineIds: new HashSet<string>(StringComparer.Ordinal) { ModelConstants.Saturn }),
        new(OptionPrefix + ThirtyTwoXCpuThreads, "Emulation.Option.segaemu.CpuMultithreading", null, null,
            EmulationSettingConstants.Disabled, EmulationSettingConstants.Disabled,
            [new(EmulationSettingConstants.Disabled, DisabledResource),
             new(EmulationSettingConstants.Enabled, "Emulation.Value.Enabled")],
            Tab: EmulationMachineTab.Cpu, RequiresRestart: true, MachineIds: OptionMachineConstants.ThirtyTwoX),
        new(OptionPrefix + MegaCdSubCpuThread, "Emulation.Option.segaemu.MegaCdSubCpuThread", null, null,
            EmulationSettingConstants.Disabled, EmulationSettingConstants.Disabled,
            [new(EmulationSettingConstants.Disabled, DisabledResource),
             new(EmulationSettingConstants.Enabled, "Emulation.Value.Enabled")],
            Tab: EmulationMachineTab.Cpu, RequiresRestart: true, MachineIds: OptionMachineConstants.MegaCd),
        new(
            OptionPrefix + ScuDsp, ScuDspLabel, null, null,
            Interpreter, Interpreter,
            [new(Interpreter, InterpreterLabel), new(Dynarec, DynarecLabel)],
            Tab: EmulationMachineTab.Cpu, RequiresRestart: true,
            MachineIds: new HashSet<string>(StringComparer.Ordinal) { ModelConstants.Saturn }),
        new(
            "segaemu_scsp_engine", "Emulation.Option.segaemu.scsp_engine", null, null,
#if USE_SCSP2
            "scsp2", "scsp2",
#else
            "legacy", "legacy",
#endif
            [new("legacy", "Emulation.Value.ScspLegacy"), new("pipeline", "Emulation.Value.ScspPipeline"),
             new("scsp2", "Emulation.Value.Scsp2"), new("accurate", "Emulation.Value.ScspAccurate")],
            Tab: EmulationMachineTab.Audio, RequiresRestart: true,
            MachineIds: new HashSet<string>(StringComparer.Ordinal) { ModelConstants.Saturn }),
        new(
            "segaemu_sh2_cache",
            "Emulation.Option.ymir.ymir_sh2_cache",
            "Emulation.Option.ymir.ymir_sh2_cache.Description",
            null, "disabled", "disabled",
            [
                new("disabled", "Emulation.Option.ymir.ymir_sh2_cache.Value.disabled"),
                new("enabled", "Emulation.Option.ymir.ymir_sh2_cache.Value.enabled")
            ],
            Tab: EmulationMachineTab.Cpu,
            RequiresRestart: true,
            MachineIds: new HashSet<string>(StringComparer.Ordinal) { ModelConstants.Saturn }
        ),
        new(
            "segaemu_cdblock_lle",
            "Emulation.Option.ymir.ymir_cdblock_lle",
            "Emulation.Option.ymir.ymir_cdblock_lle.Description",
            null, "disabled", "disabled",
            [
                new("disabled", "Emulation.Option.ymir.ymir_cdblock_lle.Value.disabled"),
                new("enabled", "Emulation.Option.ymir.ymir_cdblock_lle.Value.enabled")
            ],
            Tab: EmulationMachineTab.Storage,
            RequiresRestart: true,
            MachineIds: new HashSet<string>(StringComparer.Ordinal) { ModelConstants.Saturn }
        ),
        new(
            "segaemu_sg1000_model",
            "Emulation.Option.segaemu.segaemu_sg1000_model",
            "Emulation.Option.segaemu.segaemu_sg1000_model.Description",
            null, "sg-1000", "sg-1000",
            [
                new("sg-1000", "Emulation.Option.segaemu.segaemu_sg1000_model.Value.sg-1000"),
                new("sg-1000 II", "Emulation.Option.segaemu.segaemu_sg1000_model.Value.sg-1000 II"),
                new("sg-1000 II + ram ext.", "Emulation.Option.segaemu.segaemu_sg1000_model.Value.sg-1000 II + ram ext.")
            ],
            Tab: EmulationMachineTab.General,
            RequiresRestart: true,
            MachineIds: OptionMachineConstants.Sg1000
        ),
        new(
            "segaemu_region_detect",
            "Emulation.Option.segaemu.segaemu_region_detect",
            "Emulation.Option.segaemu.segaemu_region_detect.Description",
            null,
            "auto",
            "auto",
            [
                new("auto", "Emulation.Option.segaemu.segaemu_region_detect.Value.auto"),
                new("ntsc-u", "USA"),
                new("pal", "EUR"),
                new("ntsc-j", "JAP")
            ],
            Tab: EmulationMachineTab.Cpu,
            RequiresRestart: true
        ),
        new(
            "segaemu_vdp_mode",
            "Emulation.Option.segaemu.segaemu_vdp_mode",
            "Emulation.Option.segaemu.segaemu_vdp_mode.Description",
            null,
            "auto",
            "auto",
            [
                new("auto", "Emulation.Option.segaemu.segaemu_vdp_mode.Value.auto"),
                new("60hz", "Emulation.Option.segaemu.segaemu_vdp_mode.Value.60hz"),
                new("50hz", "Emulation.Option.segaemu.segaemu_vdp_mode.Value.50hz")
            ],
            Tab: EmulationMachineTab.Video,
            RequiresRestart: true
        ),
        new(
            "segaemu_bios",
            "Emulation.Option.segaemu.segaemu_bios",
            "Emulation.Option.segaemu.segaemu_bios.Description",
            null,
            "enabled",
            "enabled",
            [new("disabled", "Emulation.Option.segaemu.segaemu_bios.Value.disabled"), new("enabled", "Emulation.Option.segaemu.segaemu_bios.Value.enabled")],
            Tab: EmulationMachineTab.Rom,
            RequiresRestart: true,
            MachineIds: OptionMachineConstants.BootRomSystems
        ),
        new(
            "segaemu_system_bram",
            "Emulation.Option.segaemu.segaemu_system_bram",
            "Emulation.Option.segaemu.segaemu_system_bram.Description",
            null,
            "per bios",
            "per bios",
            [new("per bios", "Emulation.Option.segaemu.segaemu_system_bram.Value.per bios"), new("per game", "Emulation.Option.segaemu.segaemu_system_bram.Value.per game")],
            Tab: EmulationMachineTab.Storage,
            RequiresRestart: true,
            MachineIds: OptionMachineConstants.MegaCd
        ),
        new(
            "segaemu_cart_bram",
            "Emulation.Option.segaemu.segaemu_cart_bram",
            "Emulation.Option.segaemu.segaemu_cart_bram.Description",
            null,
            "per cart",
            "per cart",
            [new("per cart", "Emulation.Option.segaemu.segaemu_cart_bram.Value.per cart"), new("per game", "Emulation.Option.segaemu.segaemu_cart_bram.Value.per game")],
            Tab: EmulationMachineTab.Storage,
            RequiresRestart: true,
            MachineIds: OptionMachineConstants.MegaCd
        ),
        new(
            "segaemu_cart_size",
            "Emulation.Option.segaemu.segaemu_cart_size",
            "Emulation.Option.segaemu.segaemu_cart_size.Description",
            null,
            "disabled",
            "disabled",
            [
                new("disabled", "Emulation.Option.segaemu.segaemu_cart_size.Value.disabled"),
                new("128k", "Emulation.Option.segaemu.segaemu_cart_size.Value.128k"),
                new("256k", "Emulation.Option.segaemu.segaemu_cart_size.Value.256k"),
                new("512k", "Emulation.Option.segaemu.segaemu_cart_size.Value.512k"),
                new("1meg", "Emulation.Option.segaemu.segaemu_cart_size.Value.1meg"),
                new("2meg", "Emulation.Option.segaemu.segaemu_cart_size.Value.2meg"),
                new("4meg", "Emulation.Option.segaemu.segaemu_cart_size.Value.4meg")
            ],
            Tab: EmulationMachineTab.Storage,
            RequiresRestart: true,
            MachineIds: OptionMachineConstants.MegaCd
        ),
        new(
            "segaemu_add_on",
            "Emulation.Option.segaemu.segaemu_add_on",
            "Emulation.Option.segaemu.segaemu_add_on.Description",
            null,
            "auto",
            "auto",
            [
                new("auto", "Emulation.Option.segaemu.segaemu_add_on.Value.auto"),
                new("sega/mega cd", "Emulation.Option.segaemu.segaemu_add_on.Value.sega/mega cd"),
                new("megasd", "Emulation.Option.segaemu.segaemu_add_on.Value.megasd"),
                new("none", "Emulation.Option.segaemu.segaemu_add_on.Value.none")
            ],
            Tab: EmulationMachineTab.General,
            RequiresRestart: true,
            MachineIds: OptionMachineConstants.MegaDrive
        ),
        new(
            "segaemu_lock_on",
            "Emulation.Option.segaemu.segaemu_lock_on",
            "Emulation.Option.segaemu.segaemu_lock_on.Description",
            null,
            "disabled",
            "disabled",
            [
                new("disabled", "Emulation.Option.segaemu.segaemu_lock_on.Value.disabled"),
                new("game genie", "Emulation.Option.segaemu.segaemu_lock_on.Value.game genie"),
                new("action replay (pro)", "Emulation.Option.segaemu.segaemu_lock_on.Value.action replay (pro)"),
                new("sonic & knuckles", "Emulation.Option.segaemu.segaemu_lock_on.Value.sonic & knuckles")
            ],
            Tab: EmulationMachineTab.Rom,
            RequiresRestart: true,
            MachineIds: OptionMachineConstants.LockOn
        ),
        new(
            "segaemu_aspect_ratio",
            "Emulation.Option.segaemu.segaemu_aspect_ratio",
            "Emulation.Option.segaemu.segaemu_aspect_ratio.Description",
            null,
            "auto",
            "auto",
            [
                new("auto", "Emulation.Option.segaemu.segaemu_aspect_ratio.Value.auto"),
                new("NTSC PAR", "Emulation.Option.segaemu.segaemu_aspect_ratio.Value.NTSC PAR"),
                new("PAL PAR", "Emulation.Option.segaemu.segaemu_aspect_ratio.Value.PAL PAR"),
                new("4:3", "Emulation.Option.segaemu.segaemu_aspect_ratio.Value.4:3"),
                new("Uncorrected", "Emulation.Option.segaemu.segaemu_aspect_ratio.Value.Uncorrected")
            ],
            Tab: EmulationMachineTab.Video,
            RequiresRestart: false
        ),
        new(
            "segaemu_overscan",
            "Emulation.Option.segaemu.segaemu_overscan",
            "Emulation.Option.segaemu.segaemu_overscan.Description",
            null,
            "disabled",
            "disabled",
            [
                new("disabled", "Emulation.Option.segaemu.segaemu_overscan.Value.disabled"),
                new("top/bottom", "Emulation.Option.segaemu.segaemu_overscan.Value.top/bottom"),
                new("left/right", "Emulation.Option.segaemu.segaemu_overscan.Value.left/right"),
                new("full", "Emulation.Option.segaemu.segaemu_overscan.Value.full")
            ],
            Tab: EmulationMachineTab.Video,
            RequiresRestart: false
        ),
        new(
            "segaemu_left_border",
            "Emulation.Option.segaemu.segaemu_left_border",
            "Emulation.Option.segaemu.segaemu_left_border.Description",
            null,
            "disabled",
            "disabled",
            [
                new("disabled", "Emulation.Option.segaemu.segaemu_left_border.Value.disabled"),
                new("left border", "Emulation.Option.segaemu.segaemu_left_border.Value.left border"),
                new("left & right borders", "Emulation.Option.segaemu.segaemu_left_border.Value.left & right borders")
            ],
            Tab: EmulationMachineTab.Video,
            RequiresRestart: false
        ),
        new(
            "segaemu_gg_extra",
            "Emulation.Option.segaemu.segaemu_gg_extra",
            "Emulation.Option.segaemu.segaemu_gg_extra.Description",
            null,
            "disabled",
            "disabled",
            [new("disabled", "Emulation.Option.segaemu.segaemu_gg_extra.Value.disabled"), new("enabled", "Emulation.Option.segaemu.segaemu_gg_extra.Value.enabled")],
            Tab: EmulationMachineTab.Video,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.GameGear
        ),
        new(
            "segaemu_blargg_ntsc_filter",
            "Emulation.Option.segaemu.segaemu_blargg_ntsc_filter",
            "Emulation.Option.segaemu.segaemu_blargg_ntsc_filter.Description",
            null,
            "disabled",
            "disabled",
            [
                new("disabled", "Emulation.Option.segaemu.segaemu_blargg_ntsc_filter.Value.disabled"),
                new("monochrome", "Emulation.Option.segaemu.segaemu_blargg_ntsc_filter.Value.monochrome"),
                new("composite", "Emulation.Option.segaemu.segaemu_blargg_ntsc_filter.Value.composite"),
                new("svideo", "Emulation.Option.segaemu.segaemu_blargg_ntsc_filter.Value.svideo"),
                new("rgb", "Emulation.Option.segaemu.segaemu_blargg_ntsc_filter.Value.rgb")
            ],
            Tab: EmulationMachineTab.Video,
            RequiresRestart: false
        ),
        new(
            "segaemu_lcd_filter",
            "Emulation.Option.segaemu.segaemu_lcd_filter",
            "Emulation.Option.segaemu.segaemu_lcd_filter.Description",
            null,
            "disabled",
            "disabled",
            [new("disabled", "Emulation.Option.segaemu.segaemu_lcd_filter.Value.disabled"), new("enabled", "Emulation.Option.segaemu.segaemu_lcd_filter.Value.enabled")],
            Tab: EmulationMachineTab.Video,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.GameGear
        ),
        new(
            "segaemu_render",
            "Emulation.Option.segaemu.segaemu_render",
            "Emulation.Option.segaemu.segaemu_render.Description",
            null,
            "single field",
            "single field",
            [new("single field", "Emulation.Option.segaemu.segaemu_render.Value.single field"), new("double field", "Emulation.Option.segaemu.segaemu_render.Value.double field")],
            Tab: EmulationMachineTab.Video,
            RequiresRestart: false
        ),
        new(
            "segaemu_frameskip",
            "Emulation.Option.segaemu.segaemu_frameskip",
            "Emulation.Option.segaemu.segaemu_frameskip.Description",
            null,
            "disabled",
            "disabled",
            [
                new("disabled", "Emulation.Option.segaemu.segaemu_frameskip.Value.disabled"),
                new("auto", "Emulation.Option.segaemu.segaemu_frameskip.Value.auto"),
                new("manual", "Emulation.Option.segaemu.segaemu_frameskip.Value.manual")
            ],
            Tab: EmulationMachineTab.Video,
            RequiresRestart: false
        ),
        new(
            "segaemu_frameskip_threshold",
            "Emulation.Option.segaemu.segaemu_frameskip_threshold",
            "Emulation.Option.segaemu.segaemu_frameskip_threshold.Description",
            null,
            "33",
            "33",
            [
                new("15", "Emulation.Option.segaemu.segaemu_frameskip_threshold.Value.15"),
                new("18", "Emulation.Option.segaemu.segaemu_frameskip_threshold.Value.18"),
                new("21", "Emulation.Option.segaemu.segaemu_frameskip_threshold.Value.21"),
                new("24", "Emulation.Option.segaemu.segaemu_frameskip_threshold.Value.24"),
                new("27", "Emulation.Option.segaemu.segaemu_frameskip_threshold.Value.27"),
                new("30", "Emulation.Option.segaemu.segaemu_frameskip_threshold.Value.30"),
                new("33", "Emulation.Option.segaemu.segaemu_frameskip_threshold.Value.33"),
                new("36", "Emulation.Option.segaemu.segaemu_frameskip_threshold.Value.36"),
                new("39", "Emulation.Option.segaemu.segaemu_frameskip_threshold.Value.39"),
                new("42", "Emulation.Option.segaemu.segaemu_frameskip_threshold.Value.42"),
                new("45", "Emulation.Option.segaemu.segaemu_frameskip_threshold.Value.45"),
                new("48", "Emulation.Option.segaemu.segaemu_frameskip_threshold.Value.48"),
                new("51", "Emulation.Option.segaemu.segaemu_frameskip_threshold.Value.51"),
                new("54", "Emulation.Option.segaemu.segaemu_frameskip_threshold.Value.54"),
                new("57", "Emulation.Option.segaemu.segaemu_frameskip_threshold.Value.57"),
                new("60", "Emulation.Option.segaemu.segaemu_frameskip_threshold.Value.60")
            ],
            Tab: EmulationMachineTab.Video,
            RequiresRestart: false
        ),
        new(
            "segaemu_ym2413",
            "Emulation.Option.segaemu.segaemu_ym2413",
            "Emulation.Option.segaemu.segaemu_ym2413.Description",
            null,
            "auto",
            "auto",
            [
                new("auto", "Emulation.Option.segaemu.segaemu_ym2413.Value.auto"),
                new("disabled", "Emulation.Option.segaemu.segaemu_ym2413.Value.disabled"),
                new("enabled", "Emulation.Option.segaemu.segaemu_ym2413.Value.enabled")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: true,
            MachineIds: OptionMachineConstants.MasterSystem
        ),
        new(
            "segaemu_ym2413_core",
            "Emulation.Option.segaemu.segaemu_ym2413_core",
            "Emulation.Option.segaemu.segaemu_ym2413_core.Description",
            null,
            "mame",
            "mame",
            [new("mame", "Emulation.Option.segaemu.segaemu_ym2413_core.Value.mame"), new("nuked", "Emulation.Option.segaemu.segaemu_ym2413_core.Value.nuked")],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: true,
            MachineIds: OptionMachineConstants.MasterSystem
        ),
        new(
            "segaemu_fm_engine",
            "Emulation.Option.segaemu.FmEngine",
            "Emulation.Option.segaemu.FmEngine.Description",
            null,
            "sample",
            "sample",
            [new("sample", "Emulation.Option.segaemu.FmEngine.Sample"), new("cycle", "Emulation.Option.segaemu.FmEngine.Cycle")],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: true,
            MachineIds: OptionMachineConstants.MegaDriveAndCd
        ),
        new(
            "segaemu_fm_variant",
            "Emulation.Option.segaemu.FmVariant",
            "Emulation.Option.segaemu.FmVariant.Description",
            null,
            "auto",
            "auto",
            [
                new("auto", "Emulation.Sega.MegaDrive.Region.Automatic"),
                new("ym2612", "Emulation.Option.segaemu.FmVariant.Ym2612"),
                new("ym3438", "Emulation.Option.segaemu.FmVariant.Ym3438")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: true,
            MachineIds: OptionMachineConstants.MegaDriveAndCd
        ),
        new(
            "segaemu_sound_output",
            "Emulation.Option.segaemu.segaemu_sound_output",
            "Emulation.Option.segaemu.segaemu_sound_output.Description",
            null,
            "stereo",
            "stereo",
            [new("stereo", "Emulation.Option.segaemu.segaemu_sound_output.Value.stereo"), new("mono", "Emulation.Option.segaemu.segaemu_sound_output.Value.mono")],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false
        ),
        new(
            AudioFilterKey,
            "Emulation.Option.segaemu.segaemu_audio_filter",
            "Emulation.Option.segaemu.segaemu_audio_filter.Description",
            null,
            "disabled",
            "disabled",
            [
                new("disabled", "Emulation.Option.segaemu.segaemu_audio_filter.Value.disabled"),
                new("low-pass", "Emulation.Option.segaemu.segaemu_audio_filter.Value.low-pass"),
                new("EQ", "Emulation.Option.segaemu.segaemu_audio_filter.Value.EQ")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false
        ),
        new(
            "segaemu_lowpass_range",
            "Emulation.Option.segaemu.segaemu_lowpass_range",
            "Emulation.Option.segaemu.segaemu_lowpass_range.Description",
            null,
            "60",
            "60",
            [
                new("5", "Emulation.Option.segaemu.segaemu_lowpass_range.Value.5"),
                new("10", "Emulation.Option.segaemu.segaemu_lowpass_range.Value.10"),
                new("15", "Emulation.Option.segaemu.segaemu_lowpass_range.Value.15"),
                new("20", "Emulation.Option.segaemu.segaemu_lowpass_range.Value.20"),
                new("25", "Emulation.Option.segaemu.segaemu_lowpass_range.Value.25"),
                new("30", "Emulation.Option.segaemu.segaemu_lowpass_range.Value.30"),
                new("35", "Emulation.Option.segaemu.segaemu_lowpass_range.Value.35"),
                new("40", "Emulation.Option.segaemu.segaemu_lowpass_range.Value.40"),
                new("45", "Emulation.Option.segaemu.segaemu_lowpass_range.Value.45"),
                new("50", "Emulation.Option.segaemu.segaemu_lowpass_range.Value.50"),
                new("55", "Emulation.Option.segaemu.segaemu_lowpass_range.Value.55"),
                new("60", "Emulation.Option.segaemu.segaemu_lowpass_range.Value.60"),
                new("65", "Emulation.Option.segaemu.segaemu_lowpass_range.Value.65"),
                new("70", "Emulation.Option.segaemu.segaemu_lowpass_range.Value.70"),
                new("75", "Emulation.Option.segaemu.segaemu_lowpass_range.Value.75"),
                new("80", "Emulation.Option.segaemu.segaemu_lowpass_range.Value.80"),
                new("85", "Emulation.Option.segaemu.segaemu_lowpass_range.Value.85"),
                new("90", "Emulation.Option.segaemu.segaemu_lowpass_range.Value.90"),
                new("95", "Emulation.Option.segaemu.segaemu_lowpass_range.Value.95")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false
        ),
        new(
            "segaemu_psg_preamp",
            "Emulation.Option.segaemu.segaemu_psg_preamp",
            "Emulation.Option.segaemu.segaemu_psg_preamp.Description",
            null,
            "150",
            "150",
            [
                new("0", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.0"),
                new("5", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.5"),
                new("10", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.10"),
                new("15", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.15"),
                new("20", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.20"),
                new("25", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.25"),
                new("30", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.30"),
                new("35", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.35"),
                new("40", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.40"),
                new("45", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.45"),
                new("50", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.50"),
                new("55", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.55"),
                new("60", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.60"),
                new("65", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.65"),
                new("70", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.70"),
                new("75", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.75"),
                new("80", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.80"),
                new("85", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.85"),
                new("90", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.90"),
                new("95", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.95"),
                new("100", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.100"),
                new("105", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.105"),
                new("110", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.110"),
                new("115", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.115"),
                new("120", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.120"),
                new("125", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.125"),
                new("130", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.130"),
                new("135", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.135"),
                new("140", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.140"),
                new("145", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.145"),
                new("150", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.150"),
                new("155", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.155"),
                new("160", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.160"),
                new("165", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.165"),
                new("170", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.170"),
                new("175", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.175"),
                new("180", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.180"),
                new("185", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.185"),
                new("190", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.190"),
                new("195", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.195"),
                new("200", "Emulation.Option.segaemu.segaemu_psg_preamp.Value.200")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.PsgSystems
        ),
        new(
            "segaemu_fm_preamp",
            "Emulation.Option.segaemu.segaemu_fm_preamp",
            "Emulation.Option.segaemu.segaemu_fm_preamp.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.0"),
                new("5", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.5"),
                new("10", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.10"),
                new("15", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.15"),
                new("20", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.20"),
                new("25", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.25"),
                new("30", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.30"),
                new("35", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.35"),
                new("40", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.40"),
                new("45", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.45"),
                new("50", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.50"),
                new("55", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.55"),
                new("60", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.60"),
                new("65", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.65"),
                new("70", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.70"),
                new("75", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.75"),
                new("80", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.80"),
                new("85", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.85"),
                new("90", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.90"),
                new("95", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.95"),
                new("100", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.100"),
                new("105", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.105"),
                new("110", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.110"),
                new("115", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.115"),
                new("120", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.120"),
                new("125", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.125"),
                new("130", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.130"),
                new("135", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.135"),
                new("140", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.140"),
                new("145", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.145"),
                new("150", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.150"),
                new("155", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.155"),
                new("160", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.160"),
                new("165", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.165"),
                new("170", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.170"),
                new("175", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.175"),
                new("180", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.180"),
                new("185", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.185"),
                new("190", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.190"),
                new("195", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.195"),
                new("200", "Emulation.Option.segaemu.segaemu_fm_preamp.Value.200")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.FmSystems
        ),
        new(
            "segaemu_cdda_volume",
            "Emulation.Option.segaemu.segaemu_cdda_volume",
            "Emulation.Option.segaemu.segaemu_cdda_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.0"),
                new("5", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.5"),
                new("10", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.10"),
                new("15", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.15"),
                new("20", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.20"),
                new("25", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.25"),
                new("30", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.30"),
                new("35", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.35"),
                new("40", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.40"),
                new("45", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.45"),
                new("50", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.50"),
                new("55", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.55"),
                new("60", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.60"),
                new("65", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.65"),
                new("70", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.70"),
                new("75", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.75"),
                new("80", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.80"),
                new("85", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.85"),
                new("90", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.90"),
                new("95", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.95"),
                new("100", "Emulation.Option.segaemu.segaemu_cdda_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MegaCd
        ),
        new(
            "segaemu_pcm_volume",
            "Emulation.Option.segaemu.segaemu_pcm_volume",
            "Emulation.Option.segaemu.segaemu_pcm_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.0"),
                new("5", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.5"),
                new("10", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.10"),
                new("15", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.15"),
                new("20", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.20"),
                new("25", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.25"),
                new("30", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.30"),
                new("35", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.35"),
                new("40", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.40"),
                new("45", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.45"),
                new("50", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.50"),
                new("55", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.55"),
                new("60", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.60"),
                new("65", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.65"),
                new("70", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.70"),
                new("75", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.75"),
                new("80", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.80"),
                new("85", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.85"),
                new("90", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.90"),
                new("95", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.95"),
                new("100", "Emulation.Option.segaemu.segaemu_pcm_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MegaCd
        ),
        new(
            "segaemu_audio_eq_low",
            "Emulation.Option.segaemu.segaemu_audio_eq_low",
            "Emulation.Option.segaemu.segaemu_audio_eq_low.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.0"),
                new("5", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.5"),
                new("10", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.10"),
                new("15", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.15"),
                new("20", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.20"),
                new("25", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.25"),
                new("30", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.30"),
                new("35", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.35"),
                new("40", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.40"),
                new("45", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.45"),
                new("50", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.50"),
                new("55", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.55"),
                new("60", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.60"),
                new("65", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.65"),
                new("70", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.70"),
                new("75", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.75"),
                new("80", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.80"),
                new("85", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.85"),
                new("90", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.90"),
                new("95", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.95"),
                new("100", "Emulation.Option.segaemu.segaemu_audio_eq_low.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false
        ),
        new(
            "segaemu_audio_eq_mid",
            "Emulation.Option.segaemu.segaemu_audio_eq_mid",
            "Emulation.Option.segaemu.segaemu_audio_eq_mid.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.0"),
                new("5", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.5"),
                new("10", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.10"),
                new("15", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.15"),
                new("20", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.20"),
                new("25", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.25"),
                new("30", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.30"),
                new("35", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.35"),
                new("40", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.40"),
                new("45", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.45"),
                new("50", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.50"),
                new("55", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.55"),
                new("60", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.60"),
                new("65", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.65"),
                new("70", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.70"),
                new("75", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.75"),
                new("80", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.80"),
                new("85", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.85"),
                new("90", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.90"),
                new("95", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.95"),
                new("100", "Emulation.Option.segaemu.segaemu_audio_eq_mid.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false
        ),
        new(
            "segaemu_audio_eq_high",
            "Emulation.Option.segaemu.segaemu_audio_eq_high",
            "Emulation.Option.segaemu.segaemu_audio_eq_high.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.0"),
                new("5", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.5"),
                new("10", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.10"),
                new("15", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.15"),
                new("20", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.20"),
                new("25", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.25"),
                new("30", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.30"),
                new("35", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.35"),
                new("40", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.40"),
                new("45", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.45"),
                new("50", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.50"),
                new("55", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.55"),
                new("60", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.60"),
                new("65", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.65"),
                new("70", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.70"),
                new("75", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.75"),
                new("80", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.80"),
                new("85", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.85"),
                new("90", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.90"),
                new("95", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.95"),
                new("100", "Emulation.Option.segaemu.segaemu_audio_eq_high.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false
        ),
        new(
            "segaemu_gun_input",
            "Emulation.Option.segaemu.segaemu_gun_input",
            "Emulation.Option.segaemu.segaemu_gun_input.Description",
            null,
            "lightgun",
            "lightgun",
            [new("lightgun", "Emulation.Option.segaemu.segaemu_gun_input.Value.lightgun"), new("touchscreen", "Emulation.Option.segaemu.segaemu_gun_input.Value.touchscreen")],
            Tab: EmulationMachineTab.Controllers,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.LightgunSystems
        ),
        new(
            "segaemu_gun_cursor",
            "Emulation.Option.segaemu.segaemu_gun_cursor",
            "Emulation.Option.segaemu.segaemu_gun_cursor.Description",
            null,
            "disabled",
            "disabled",
            [new("disabled", "Emulation.Option.segaemu.segaemu_gun_cursor.Value.disabled"), new("enabled", "Emulation.Option.segaemu.segaemu_gun_cursor.Value.enabled")],
            Tab: EmulationMachineTab.Controllers,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.LightgunSystems
        ),
        new(
            "segaemu_invert_mouse",
            "Emulation.Option.segaemu.segaemu_invert_mouse",
            "Emulation.Option.segaemu.segaemu_invert_mouse.Description",
            null,
            "disabled",
            "disabled",
            [new("disabled", "Emulation.Option.segaemu.segaemu_invert_mouse.Value.disabled"), new("enabled", "Emulation.Option.segaemu.segaemu_invert_mouse.Value.enabled")],
            Tab: EmulationMachineTab.Mouse,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MegaDriveAndCd
        ),
        new(
            "segaemu_no_sprite_limit",
            "Emulation.Option.segaemu.segaemu_no_sprite_limit",
            "Emulation.Option.segaemu.segaemu_no_sprite_limit.Description",
            null,
            "disabled",
            "disabled",
            [new("disabled", "Emulation.Option.segaemu.segaemu_no_sprite_limit.Value.disabled"), new("enabled", "Emulation.Option.segaemu.segaemu_no_sprite_limit.Value.enabled")],
            Tab: EmulationMachineTab.Video,
            RequiresRestart: false
        ),
        new(
            "segaemu_enhanced_vscroll",
            "Emulation.Option.segaemu.segaemu_enhanced_vscroll",
            "Emulation.Option.segaemu.segaemu_enhanced_vscroll.Description",
            null,
            "disabled",
            "disabled",
            [new("disabled", "Emulation.Option.segaemu.segaemu_enhanced_vscroll.Value.disabled"), new("enabled", "Emulation.Option.segaemu.segaemu_enhanced_vscroll.Value.enabled")],
            Tab: EmulationMachineTab.Video,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MegaDriveAndCd
        ),
        new(
            "segaemu_enhanced_vscroll_limit",
            "Emulation.Option.segaemu.segaemu_enhanced_vscroll_limit",
            "Emulation.Option.segaemu.segaemu_enhanced_vscroll_limit.Description",
            null,
            "8",
            "8",
            [
                new("2", "Emulation.Option.segaemu.segaemu_enhanced_vscroll_limit.Value.2"),
                new("3", "Emulation.Option.segaemu.segaemu_enhanced_vscroll_limit.Value.3"),
                new("4", "Emulation.Option.segaemu.segaemu_enhanced_vscroll_limit.Value.4"),
                new("5", "Emulation.Option.segaemu.segaemu_enhanced_vscroll_limit.Value.5"),
                new("6", "Emulation.Option.segaemu.segaemu_enhanced_vscroll_limit.Value.6"),
                new("7", "Emulation.Option.segaemu.segaemu_enhanced_vscroll_limit.Value.7"),
                new("8", "Emulation.Option.segaemu.segaemu_enhanced_vscroll_limit.Value.8"),
                new("9", "Emulation.Option.segaemu.segaemu_enhanced_vscroll_limit.Value.9"),
                new("10", "Emulation.Option.segaemu.segaemu_enhanced_vscroll_limit.Value.10"),
                new("11", "Emulation.Option.segaemu.segaemu_enhanced_vscroll_limit.Value.11"),
                new("12", "Emulation.Option.segaemu.segaemu_enhanced_vscroll_limit.Value.12"),
                new("13", "Emulation.Option.segaemu.segaemu_enhanced_vscroll_limit.Value.13"),
                new("14", "Emulation.Option.segaemu.segaemu_enhanced_vscroll_limit.Value.14"),
                new("15", "Emulation.Option.segaemu.segaemu_enhanced_vscroll_limit.Value.15"),
                new("16", "Emulation.Option.segaemu.segaemu_enhanced_vscroll_limit.Value.16")
            ],
            Tab: EmulationMachineTab.Video,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MegaDriveAndCd
        ),
        new(
            "segaemu_overclock",
            "Emulation.Option.segaemu.segaemu_overclock",
            "Emulation.Option.segaemu.segaemu_overclock.Description",
            null,
            "100",
            "100",
            [
                new("100", "Emulation.Option.segaemu.segaemu_overclock.Value.100"),
                new("125", "Emulation.Option.segaemu.segaemu_overclock.Value.125"),
                new("150", "Emulation.Option.segaemu.segaemu_overclock.Value.150"),
                new("175", "Emulation.Option.segaemu.segaemu_overclock.Value.175"),
                new("200", "Emulation.Option.segaemu.segaemu_overclock.Value.200"),
                new("225", "Emulation.Option.segaemu.segaemu_overclock.Value.225"),
                new("250", "Emulation.Option.segaemu.segaemu_overclock.Value.250"),
                new("275", "Emulation.Option.segaemu.segaemu_overclock.Value.275"),
                new("300", "Emulation.Option.segaemu.segaemu_overclock.Value.300"),
                new("325", "Emulation.Option.segaemu.segaemu_overclock.Value.325"),
                new("350", "Emulation.Option.segaemu.segaemu_overclock.Value.350"),
                new("375", "Emulation.Option.segaemu.segaemu_overclock.Value.375"),
                new("400", "Emulation.Option.segaemu.segaemu_overclock.Value.400"),
                new("425", "Emulation.Option.segaemu.segaemu_overclock.Value.425"),
                new("450", "Emulation.Option.segaemu.segaemu_overclock.Value.450"),
                new("475", "Emulation.Option.segaemu.segaemu_overclock.Value.475"),
                new("500", "Emulation.Option.segaemu.segaemu_overclock.Value.500")
            ],
            Tab: EmulationMachineTab.Cpu,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MegaDriveAndCd
        ),
        new(
            "segaemu_force_dtack",
            "Emulation.Option.segaemu.segaemu_force_dtack",
            "Emulation.Option.segaemu.segaemu_force_dtack.Description",
            null,
            "enabled",
            "enabled",
            [new("enabled", "Emulation.Option.segaemu.segaemu_force_dtack.Value.enabled"), new("disabled", "Emulation.Option.segaemu.segaemu_force_dtack.Value.disabled")],
            Tab: EmulationMachineTab.Cpu,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MegaDriveAndCd
        ),
        new(
            "segaemu_addr_error",
            "Emulation.Option.segaemu.segaemu_addr_error",
            "Emulation.Option.segaemu.segaemu_addr_error.Description",
            null,
            "enabled",
            "enabled",
            [new("enabled", "Emulation.Option.segaemu.segaemu_addr_error.Value.enabled"), new("disabled", "Emulation.Option.segaemu.segaemu_addr_error.Value.disabled")],
            Tab: EmulationMachineTab.Cpu,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MegaDriveAndCd
        ),
        new(
            "segaemu_cd_latency",
            "Emulation.Option.segaemu.segaemu_cd_latency",
            "Emulation.Option.segaemu.segaemu_cd_latency.Description",
            null,
            "enabled",
            "enabled",
            [new("enabled", "Emulation.Option.segaemu.segaemu_cd_latency.Value.enabled"), new("disabled", "Emulation.Option.segaemu.segaemu_cd_latency.Value.disabled")],
            Tab: EmulationMachineTab.Storage,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MegaCd
        ),
        new(
            CdPrecacheKey,
            "Emulation.Option.segaemu.segaemu_cd_precache",
            "Emulation.Option.segaemu.segaemu_cd_precache.Description",
            null,
            "disabled",
            "disabled",
            [new("disabled", "Emulation.Option.segaemu.segaemu_cd_precache.Value.disabled"), new("enabled", "Emulation.Option.segaemu.segaemu_cd_precache.Value.enabled")],
            Tab: EmulationMachineTab.Storage,
            RequiresRestart: false,
            MachineIds: new HashSet<string>(OptionMachineConstants.MegaCd, StringComparer.Ordinal) { ModelConstants.Dreamcast }
        ),
        new(
            "segaemu_psg_channel_0_volume",
            "Emulation.Option.segaemu.segaemu_psg_channel_0_volume",
            "Emulation.Option.segaemu.segaemu_psg_channel_0_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_psg_channel_0_volume.Value.0"),
                new("10", "Emulation.Option.segaemu.segaemu_psg_channel_0_volume.Value.10"),
                new("20", "Emulation.Option.segaemu.segaemu_psg_channel_0_volume.Value.20"),
                new("30", "Emulation.Option.segaemu.segaemu_psg_channel_0_volume.Value.30"),
                new("40", "Emulation.Option.segaemu.segaemu_psg_channel_0_volume.Value.40"),
                new("50", "Emulation.Option.segaemu.segaemu_psg_channel_0_volume.Value.50"),
                new("60", "Emulation.Option.segaemu.segaemu_psg_channel_0_volume.Value.60"),
                new("70", "Emulation.Option.segaemu.segaemu_psg_channel_0_volume.Value.70"),
                new("80", "Emulation.Option.segaemu.segaemu_psg_channel_0_volume.Value.80"),
                new("90", "Emulation.Option.segaemu.segaemu_psg_channel_0_volume.Value.90"),
                new("100", "Emulation.Option.segaemu.segaemu_psg_channel_0_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.PsgSystems
        ),
        new(
            "segaemu_psg_channel_1_volume",
            "Emulation.Option.segaemu.segaemu_psg_channel_1_volume",
            "Emulation.Option.segaemu.segaemu_psg_channel_1_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_psg_channel_1_volume.Value.0"),
                new("10", "Emulation.Option.segaemu.segaemu_psg_channel_1_volume.Value.10"),
                new("20", "Emulation.Option.segaemu.segaemu_psg_channel_1_volume.Value.20"),
                new("30", "Emulation.Option.segaemu.segaemu_psg_channel_1_volume.Value.30"),
                new("40", "Emulation.Option.segaemu.segaemu_psg_channel_1_volume.Value.40"),
                new("50", "Emulation.Option.segaemu.segaemu_psg_channel_1_volume.Value.50"),
                new("60", "Emulation.Option.segaemu.segaemu_psg_channel_1_volume.Value.60"),
                new("70", "Emulation.Option.segaemu.segaemu_psg_channel_1_volume.Value.70"),
                new("80", "Emulation.Option.segaemu.segaemu_psg_channel_1_volume.Value.80"),
                new("90", "Emulation.Option.segaemu.segaemu_psg_channel_1_volume.Value.90"),
                new("100", "Emulation.Option.segaemu.segaemu_psg_channel_1_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.PsgSystems
        ),
        new(
            "segaemu_psg_channel_2_volume",
            "Emulation.Option.segaemu.segaemu_psg_channel_2_volume",
            "Emulation.Option.segaemu.segaemu_psg_channel_2_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_psg_channel_2_volume.Value.0"),
                new("10", "Emulation.Option.segaemu.segaemu_psg_channel_2_volume.Value.10"),
                new("20", "Emulation.Option.segaemu.segaemu_psg_channel_2_volume.Value.20"),
                new("30", "Emulation.Option.segaemu.segaemu_psg_channel_2_volume.Value.30"),
                new("40", "Emulation.Option.segaemu.segaemu_psg_channel_2_volume.Value.40"),
                new("50", "Emulation.Option.segaemu.segaemu_psg_channel_2_volume.Value.50"),
                new("60", "Emulation.Option.segaemu.segaemu_psg_channel_2_volume.Value.60"),
                new("70", "Emulation.Option.segaemu.segaemu_psg_channel_2_volume.Value.70"),
                new("80", "Emulation.Option.segaemu.segaemu_psg_channel_2_volume.Value.80"),
                new("90", "Emulation.Option.segaemu.segaemu_psg_channel_2_volume.Value.90"),
                new("100", "Emulation.Option.segaemu.segaemu_psg_channel_2_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.PsgSystems
        ),
        new(
            "segaemu_psg_channel_3_volume",
            "Emulation.Option.segaemu.segaemu_psg_channel_3_volume",
            "Emulation.Option.segaemu.segaemu_psg_channel_3_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_psg_channel_3_volume.Value.0"),
                new("10", "Emulation.Option.segaemu.segaemu_psg_channel_3_volume.Value.10"),
                new("20", "Emulation.Option.segaemu.segaemu_psg_channel_3_volume.Value.20"),
                new("30", "Emulation.Option.segaemu.segaemu_psg_channel_3_volume.Value.30"),
                new("40", "Emulation.Option.segaemu.segaemu_psg_channel_3_volume.Value.40"),
                new("50", "Emulation.Option.segaemu.segaemu_psg_channel_3_volume.Value.50"),
                new("60", "Emulation.Option.segaemu.segaemu_psg_channel_3_volume.Value.60"),
                new("70", "Emulation.Option.segaemu.segaemu_psg_channel_3_volume.Value.70"),
                new("80", "Emulation.Option.segaemu.segaemu_psg_channel_3_volume.Value.80"),
                new("90", "Emulation.Option.segaemu.segaemu_psg_channel_3_volume.Value.90"),
                new("100", "Emulation.Option.segaemu.segaemu_psg_channel_3_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.PsgSystems
        ),
        new(
            "segaemu_md_channel_0_volume",
            "Emulation.Option.segaemu.segaemu_md_channel_0_volume",
            "Emulation.Option.segaemu.segaemu_md_channel_0_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_md_channel_0_volume.Value.0"),
                new("10", "Emulation.Option.segaemu.segaemu_md_channel_0_volume.Value.10"),
                new("20", "Emulation.Option.segaemu.segaemu_md_channel_0_volume.Value.20"),
                new("30", "Emulation.Option.segaemu.segaemu_md_channel_0_volume.Value.30"),
                new("40", "Emulation.Option.segaemu.segaemu_md_channel_0_volume.Value.40"),
                new("50", "Emulation.Option.segaemu.segaemu_md_channel_0_volume.Value.50"),
                new("60", "Emulation.Option.segaemu.segaemu_md_channel_0_volume.Value.60"),
                new("70", "Emulation.Option.segaemu.segaemu_md_channel_0_volume.Value.70"),
                new("80", "Emulation.Option.segaemu.segaemu_md_channel_0_volume.Value.80"),
                new("90", "Emulation.Option.segaemu.segaemu_md_channel_0_volume.Value.90"),
                new("100", "Emulation.Option.segaemu.segaemu_md_channel_0_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MegaDriveAndCd
        ),
        new(
            "segaemu_md_channel_1_volume",
            "Emulation.Option.segaemu.segaemu_md_channel_1_volume",
            "Emulation.Option.segaemu.segaemu_md_channel_1_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_md_channel_1_volume.Value.0"),
                new("10", "Emulation.Option.segaemu.segaemu_md_channel_1_volume.Value.10"),
                new("20", "Emulation.Option.segaemu.segaemu_md_channel_1_volume.Value.20"),
                new("30", "Emulation.Option.segaemu.segaemu_md_channel_1_volume.Value.30"),
                new("40", "Emulation.Option.segaemu.segaemu_md_channel_1_volume.Value.40"),
                new("50", "Emulation.Option.segaemu.segaemu_md_channel_1_volume.Value.50"),
                new("60", "Emulation.Option.segaemu.segaemu_md_channel_1_volume.Value.60"),
                new("70", "Emulation.Option.segaemu.segaemu_md_channel_1_volume.Value.70"),
                new("80", "Emulation.Option.segaemu.segaemu_md_channel_1_volume.Value.80"),
                new("90", "Emulation.Option.segaemu.segaemu_md_channel_1_volume.Value.90"),
                new("100", "Emulation.Option.segaemu.segaemu_md_channel_1_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MegaDriveAndCd
        ),
        new(
            "segaemu_md_channel_2_volume",
            "Emulation.Option.segaemu.segaemu_md_channel_2_volume",
            "Emulation.Option.segaemu.segaemu_md_channel_2_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_md_channel_2_volume.Value.0"),
                new("10", "Emulation.Option.segaemu.segaemu_md_channel_2_volume.Value.10"),
                new("20", "Emulation.Option.segaemu.segaemu_md_channel_2_volume.Value.20"),
                new("30", "Emulation.Option.segaemu.segaemu_md_channel_2_volume.Value.30"),
                new("40", "Emulation.Option.segaemu.segaemu_md_channel_2_volume.Value.40"),
                new("50", "Emulation.Option.segaemu.segaemu_md_channel_2_volume.Value.50"),
                new("60", "Emulation.Option.segaemu.segaemu_md_channel_2_volume.Value.60"),
                new("70", "Emulation.Option.segaemu.segaemu_md_channel_2_volume.Value.70"),
                new("80", "Emulation.Option.segaemu.segaemu_md_channel_2_volume.Value.80"),
                new("90", "Emulation.Option.segaemu.segaemu_md_channel_2_volume.Value.90"),
                new("100", "Emulation.Option.segaemu.segaemu_md_channel_2_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MegaDriveAndCd
        ),
        new(
            "segaemu_md_channel_3_volume",
            "Emulation.Option.segaemu.segaemu_md_channel_3_volume",
            "Emulation.Option.segaemu.segaemu_md_channel_3_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_md_channel_3_volume.Value.0"),
                new("10", "Emulation.Option.segaemu.segaemu_md_channel_3_volume.Value.10"),
                new("20", "Emulation.Option.segaemu.segaemu_md_channel_3_volume.Value.20"),
                new("30", "Emulation.Option.segaemu.segaemu_md_channel_3_volume.Value.30"),
                new("40", "Emulation.Option.segaemu.segaemu_md_channel_3_volume.Value.40"),
                new("50", "Emulation.Option.segaemu.segaemu_md_channel_3_volume.Value.50"),
                new("60", "Emulation.Option.segaemu.segaemu_md_channel_3_volume.Value.60"),
                new("70", "Emulation.Option.segaemu.segaemu_md_channel_3_volume.Value.70"),
                new("80", "Emulation.Option.segaemu.segaemu_md_channel_3_volume.Value.80"),
                new("90", "Emulation.Option.segaemu.segaemu_md_channel_3_volume.Value.90"),
                new("100", "Emulation.Option.segaemu.segaemu_md_channel_3_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MegaDriveAndCd
        ),
        new(
            "segaemu_md_channel_4_volume",
            "Emulation.Option.segaemu.segaemu_md_channel_4_volume",
            "Emulation.Option.segaemu.segaemu_md_channel_4_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_md_channel_4_volume.Value.0"),
                new("10", "Emulation.Option.segaemu.segaemu_md_channel_4_volume.Value.10"),
                new("20", "Emulation.Option.segaemu.segaemu_md_channel_4_volume.Value.20"),
                new("30", "Emulation.Option.segaemu.segaemu_md_channel_4_volume.Value.30"),
                new("40", "Emulation.Option.segaemu.segaemu_md_channel_4_volume.Value.40"),
                new("50", "Emulation.Option.segaemu.segaemu_md_channel_4_volume.Value.50"),
                new("60", "Emulation.Option.segaemu.segaemu_md_channel_4_volume.Value.60"),
                new("70", "Emulation.Option.segaemu.segaemu_md_channel_4_volume.Value.70"),
                new("80", "Emulation.Option.segaemu.segaemu_md_channel_4_volume.Value.80"),
                new("90", "Emulation.Option.segaemu.segaemu_md_channel_4_volume.Value.90"),
                new("100", "Emulation.Option.segaemu.segaemu_md_channel_4_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MegaDriveAndCd
        ),
        new(
            "segaemu_md_channel_5_volume",
            "Emulation.Option.segaemu.segaemu_md_channel_5_volume",
            "Emulation.Option.segaemu.segaemu_md_channel_5_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_md_channel_5_volume.Value.0"),
                new("10", "Emulation.Option.segaemu.segaemu_md_channel_5_volume.Value.10"),
                new("20", "Emulation.Option.segaemu.segaemu_md_channel_5_volume.Value.20"),
                new("30", "Emulation.Option.segaemu.segaemu_md_channel_5_volume.Value.30"),
                new("40", "Emulation.Option.segaemu.segaemu_md_channel_5_volume.Value.40"),
                new("50", "Emulation.Option.segaemu.segaemu_md_channel_5_volume.Value.50"),
                new("60", "Emulation.Option.segaemu.segaemu_md_channel_5_volume.Value.60"),
                new("70", "Emulation.Option.segaemu.segaemu_md_channel_5_volume.Value.70"),
                new("80", "Emulation.Option.segaemu.segaemu_md_channel_5_volume.Value.80"),
                new("90", "Emulation.Option.segaemu.segaemu_md_channel_5_volume.Value.90"),
                new("100", "Emulation.Option.segaemu.segaemu_md_channel_5_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MegaDriveAndCd
        ),
        new(
            "segaemu_sms_fm_channel_0_volume",
            "Emulation.Option.segaemu.segaemu_sms_fm_channel_0_volume",
            "Emulation.Option.segaemu.segaemu_sms_fm_channel_0_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_sms_fm_channel_0_volume.Value.0"),
                new("10", "Emulation.Option.segaemu.segaemu_sms_fm_channel_0_volume.Value.10"),
                new("20", "Emulation.Option.segaemu.segaemu_sms_fm_channel_0_volume.Value.20"),
                new("30", "Emulation.Option.segaemu.segaemu_sms_fm_channel_0_volume.Value.30"),
                new("40", "Emulation.Option.segaemu.segaemu_sms_fm_channel_0_volume.Value.40"),
                new("50", "Emulation.Option.segaemu.segaemu_sms_fm_channel_0_volume.Value.50"),
                new("60", "Emulation.Option.segaemu.segaemu_sms_fm_channel_0_volume.Value.60"),
                new("70", "Emulation.Option.segaemu.segaemu_sms_fm_channel_0_volume.Value.70"),
                new("80", "Emulation.Option.segaemu.segaemu_sms_fm_channel_0_volume.Value.80"),
                new("90", "Emulation.Option.segaemu.segaemu_sms_fm_channel_0_volume.Value.90"),
                new("100", "Emulation.Option.segaemu.segaemu_sms_fm_channel_0_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MasterSystem
        ),
        new(
            "segaemu_sms_fm_channel_1_volume",
            "Emulation.Option.segaemu.segaemu_sms_fm_channel_1_volume",
            "Emulation.Option.segaemu.segaemu_sms_fm_channel_1_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_sms_fm_channel_1_volume.Value.0"),
                new("10", "Emulation.Option.segaemu.segaemu_sms_fm_channel_1_volume.Value.10"),
                new("20", "Emulation.Option.segaemu.segaemu_sms_fm_channel_1_volume.Value.20"),
                new("30", "Emulation.Option.segaemu.segaemu_sms_fm_channel_1_volume.Value.30"),
                new("40", "Emulation.Option.segaemu.segaemu_sms_fm_channel_1_volume.Value.40"),
                new("50", "Emulation.Option.segaemu.segaemu_sms_fm_channel_1_volume.Value.50"),
                new("60", "Emulation.Option.segaemu.segaemu_sms_fm_channel_1_volume.Value.60"),
                new("70", "Emulation.Option.segaemu.segaemu_sms_fm_channel_1_volume.Value.70"),
                new("80", "Emulation.Option.segaemu.segaemu_sms_fm_channel_1_volume.Value.80"),
                new("90", "Emulation.Option.segaemu.segaemu_sms_fm_channel_1_volume.Value.90"),
                new("100", "Emulation.Option.segaemu.segaemu_sms_fm_channel_1_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MasterSystem
        ),
        new(
            "segaemu_sms_fm_channel_2_volume",
            "Emulation.Option.segaemu.segaemu_sms_fm_channel_2_volume",
            "Emulation.Option.segaemu.segaemu_sms_fm_channel_2_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_sms_fm_channel_2_volume.Value.0"),
                new("10", "Emulation.Option.segaemu.segaemu_sms_fm_channel_2_volume.Value.10"),
                new("20", "Emulation.Option.segaemu.segaemu_sms_fm_channel_2_volume.Value.20"),
                new("30", "Emulation.Option.segaemu.segaemu_sms_fm_channel_2_volume.Value.30"),
                new("40", "Emulation.Option.segaemu.segaemu_sms_fm_channel_2_volume.Value.40"),
                new("50", "Emulation.Option.segaemu.segaemu_sms_fm_channel_2_volume.Value.50"),
                new("60", "Emulation.Option.segaemu.segaemu_sms_fm_channel_2_volume.Value.60"),
                new("70", "Emulation.Option.segaemu.segaemu_sms_fm_channel_2_volume.Value.70"),
                new("80", "Emulation.Option.segaemu.segaemu_sms_fm_channel_2_volume.Value.80"),
                new("90", "Emulation.Option.segaemu.segaemu_sms_fm_channel_2_volume.Value.90"),
                new("100", "Emulation.Option.segaemu.segaemu_sms_fm_channel_2_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MasterSystem
        ),
        new(
            "segaemu_sms_fm_channel_3_volume",
            "Emulation.Option.segaemu.segaemu_sms_fm_channel_3_volume",
            "Emulation.Option.segaemu.segaemu_sms_fm_channel_3_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_sms_fm_channel_3_volume.Value.0"),
                new("10", "Emulation.Option.segaemu.segaemu_sms_fm_channel_3_volume.Value.10"),
                new("20", "Emulation.Option.segaemu.segaemu_sms_fm_channel_3_volume.Value.20"),
                new("30", "Emulation.Option.segaemu.segaemu_sms_fm_channel_3_volume.Value.30"),
                new("40", "Emulation.Option.segaemu.segaemu_sms_fm_channel_3_volume.Value.40"),
                new("50", "Emulation.Option.segaemu.segaemu_sms_fm_channel_3_volume.Value.50"),
                new("60", "Emulation.Option.segaemu.segaemu_sms_fm_channel_3_volume.Value.60"),
                new("70", "Emulation.Option.segaemu.segaemu_sms_fm_channel_3_volume.Value.70"),
                new("80", "Emulation.Option.segaemu.segaemu_sms_fm_channel_3_volume.Value.80"),
                new("90", "Emulation.Option.segaemu.segaemu_sms_fm_channel_3_volume.Value.90"),
                new("100", "Emulation.Option.segaemu.segaemu_sms_fm_channel_3_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MasterSystem
        ),
        new(
            "segaemu_sms_fm_channel_4_volume",
            "Emulation.Option.segaemu.segaemu_sms_fm_channel_4_volume",
            "Emulation.Option.segaemu.segaemu_sms_fm_channel_4_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_sms_fm_channel_4_volume.Value.0"),
                new("10", "Emulation.Option.segaemu.segaemu_sms_fm_channel_4_volume.Value.10"),
                new("20", "Emulation.Option.segaemu.segaemu_sms_fm_channel_4_volume.Value.20"),
                new("30", "Emulation.Option.segaemu.segaemu_sms_fm_channel_4_volume.Value.30"),
                new("40", "Emulation.Option.segaemu.segaemu_sms_fm_channel_4_volume.Value.40"),
                new("50", "Emulation.Option.segaemu.segaemu_sms_fm_channel_4_volume.Value.50"),
                new("60", "Emulation.Option.segaemu.segaemu_sms_fm_channel_4_volume.Value.60"),
                new("70", "Emulation.Option.segaemu.segaemu_sms_fm_channel_4_volume.Value.70"),
                new("80", "Emulation.Option.segaemu.segaemu_sms_fm_channel_4_volume.Value.80"),
                new("90", "Emulation.Option.segaemu.segaemu_sms_fm_channel_4_volume.Value.90"),
                new("100", "Emulation.Option.segaemu.segaemu_sms_fm_channel_4_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MasterSystem
        ),
        new(
            "segaemu_sms_fm_channel_5_volume",
            "Emulation.Option.segaemu.segaemu_sms_fm_channel_5_volume",
            "Emulation.Option.segaemu.segaemu_sms_fm_channel_5_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_sms_fm_channel_5_volume.Value.0"),
                new("10", "Emulation.Option.segaemu.segaemu_sms_fm_channel_5_volume.Value.10"),
                new("20", "Emulation.Option.segaemu.segaemu_sms_fm_channel_5_volume.Value.20"),
                new("30", "Emulation.Option.segaemu.segaemu_sms_fm_channel_5_volume.Value.30"),
                new("40", "Emulation.Option.segaemu.segaemu_sms_fm_channel_5_volume.Value.40"),
                new("50", "Emulation.Option.segaemu.segaemu_sms_fm_channel_5_volume.Value.50"),
                new("60", "Emulation.Option.segaemu.segaemu_sms_fm_channel_5_volume.Value.60"),
                new("70", "Emulation.Option.segaemu.segaemu_sms_fm_channel_5_volume.Value.70"),
                new("80", "Emulation.Option.segaemu.segaemu_sms_fm_channel_5_volume.Value.80"),
                new("90", "Emulation.Option.segaemu.segaemu_sms_fm_channel_5_volume.Value.90"),
                new("100", "Emulation.Option.segaemu.segaemu_sms_fm_channel_5_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MasterSystem
        ),
        new(
            "segaemu_sms_fm_channel_6_volume",
            "Emulation.Option.segaemu.segaemu_sms_fm_channel_6_volume",
            "Emulation.Option.segaemu.segaemu_sms_fm_channel_6_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_sms_fm_channel_6_volume.Value.0"),
                new("10", "Emulation.Option.segaemu.segaemu_sms_fm_channel_6_volume.Value.10"),
                new("20", "Emulation.Option.segaemu.segaemu_sms_fm_channel_6_volume.Value.20"),
                new("30", "Emulation.Option.segaemu.segaemu_sms_fm_channel_6_volume.Value.30"),
                new("40", "Emulation.Option.segaemu.segaemu_sms_fm_channel_6_volume.Value.40"),
                new("50", "Emulation.Option.segaemu.segaemu_sms_fm_channel_6_volume.Value.50"),
                new("60", "Emulation.Option.segaemu.segaemu_sms_fm_channel_6_volume.Value.60"),
                new("70", "Emulation.Option.segaemu.segaemu_sms_fm_channel_6_volume.Value.70"),
                new("80", "Emulation.Option.segaemu.segaemu_sms_fm_channel_6_volume.Value.80"),
                new("90", "Emulation.Option.segaemu.segaemu_sms_fm_channel_6_volume.Value.90"),
                new("100", "Emulation.Option.segaemu.segaemu_sms_fm_channel_6_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MasterSystem
        ),
        new(
            "segaemu_sms_fm_channel_7_volume",
            "Emulation.Option.segaemu.segaemu_sms_fm_channel_7_volume",
            "Emulation.Option.segaemu.segaemu_sms_fm_channel_7_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_sms_fm_channel_7_volume.Value.0"),
                new("10", "Emulation.Option.segaemu.segaemu_sms_fm_channel_7_volume.Value.10"),
                new("20", "Emulation.Option.segaemu.segaemu_sms_fm_channel_7_volume.Value.20"),
                new("30", "Emulation.Option.segaemu.segaemu_sms_fm_channel_7_volume.Value.30"),
                new("40", "Emulation.Option.segaemu.segaemu_sms_fm_channel_7_volume.Value.40"),
                new("50", "Emulation.Option.segaemu.segaemu_sms_fm_channel_7_volume.Value.50"),
                new("60", "Emulation.Option.segaemu.segaemu_sms_fm_channel_7_volume.Value.60"),
                new("70", "Emulation.Option.segaemu.segaemu_sms_fm_channel_7_volume.Value.70"),
                new("80", "Emulation.Option.segaemu.segaemu_sms_fm_channel_7_volume.Value.80"),
                new("90", "Emulation.Option.segaemu.segaemu_sms_fm_channel_7_volume.Value.90"),
                new("100", "Emulation.Option.segaemu.segaemu_sms_fm_channel_7_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MasterSystem
        ),
        new(
            "segaemu_sms_fm_channel_8_volume",
            "Emulation.Option.segaemu.segaemu_sms_fm_channel_8_volume",
            "Emulation.Option.segaemu.segaemu_sms_fm_channel_8_volume.Description",
            null,
            "100",
            "100",
            [
                new("0", "Emulation.Option.segaemu.segaemu_sms_fm_channel_8_volume.Value.0"),
                new("10", "Emulation.Option.segaemu.segaemu_sms_fm_channel_8_volume.Value.10"),
                new("20", "Emulation.Option.segaemu.segaemu_sms_fm_channel_8_volume.Value.20"),
                new("30", "Emulation.Option.segaemu.segaemu_sms_fm_channel_8_volume.Value.30"),
                new("40", "Emulation.Option.segaemu.segaemu_sms_fm_channel_8_volume.Value.40"),
                new("50", "Emulation.Option.segaemu.segaemu_sms_fm_channel_8_volume.Value.50"),
                new("60", "Emulation.Option.segaemu.segaemu_sms_fm_channel_8_volume.Value.60"),
                new("70", "Emulation.Option.segaemu.segaemu_sms_fm_channel_8_volume.Value.70"),
                new("80", "Emulation.Option.segaemu.segaemu_sms_fm_channel_8_volume.Value.80"),
                new("90", "Emulation.Option.segaemu.segaemu_sms_fm_channel_8_volume.Value.90"),
                new("100", "Emulation.Option.segaemu.segaemu_sms_fm_channel_8_volume.Value.100")
            ],
            Tab: EmulationMachineTab.Audio,
            RequiresRestart: false,
            MachineIds: OptionMachineConstants.MasterSystem
        ),

    ];
    internal const string SvpCpu = "svp_cpu";
}
