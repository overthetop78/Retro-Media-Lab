using System.IO;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.Common.Interop.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.Common.Interop.Factories;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services.Disk;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services.Ports;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services.Printer;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;
using RetroMediaLab.Network;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Factories;

internal sealed partial class MachineFactory : CoreMachineFactory, IEmulatorCapabilities, IEmulatorMachineDefaults
{
    bool IEmulatorCapabilities.SupportsNoContent => true;
    public override Emulator Emulator => Emulator.SegaEmu;
    public bool IsDefaultFor(string machineId) => machineId is ModelConstants.MasterSystemII or ModelConstants.MegaDriveII or ModelConstants.MegaCdSecond;
    protected override CoreDefinition CoreDefinition => CoreConstants.Definition;
    protected override MachineConfiguration Configure(MachineConfiguration configuration) =>
        base.Configure(NormalizeDreamcastRenderer(configuration));

    private static MachineConfiguration NormalizeDreamcastRenderer(MachineConfiguration configuration)
    {
        if (configuration.Model != ModelConstants.Dreamcast || configuration.Options is not { } options)
            return configuration;

        string? renderer = options.GetValueOrDefault(OptionConstants.DreamcastRendererKey) switch
        {
            nameof(PvrFrameBackend.Direct3D11Oit) => nameof(PvrFrameBackend.Direct3D11),
            nameof(PvrFrameBackend.OpenGlOit) => nameof(PvrFrameBackend.OpenGl),
            nameof(PvrFrameBackend.VulkanOit) => nameof(PvrFrameBackend.Vulkan),
            _ => null
        };
        if (renderer is null)
            return configuration;

        var normalized = new Dictionary<string, string>(options, StringComparer.Ordinal)
        {
            [OptionConstants.DreamcastRendererKey] = renderer
        };
        normalized.TryAdd(OptionConstants.DreamcastOitKey, EmulationSettingConstants.Enabled);
        return configuration with { Options = normalized };
    }

    public override IReadOnlyList<EmulationSettingsBlock> DescribeSettings(MachineConfiguration configuration, EmulatorManagementContext? context = null) =>
        base.DescribeSettings(NormalizeDreamcastRenderer(configuration), context).Select(block => block with
        {
            Fields = block.Fields.Select(field => configuration.Model == ModelConstants.Dreamcast && OptionConstants.IsLegacyVideoOption(field.Id)
                ? field with { IsVisible = false }
                : field.Id == OptionConstants.Sub68000Key
                    ? field with { IsVisible = field.IsVisible && (ModelConstants.HasMegaCd(configuration.Model) || configuration.MegaCdEnabled) }
                : field.Id == OptionConstants.Sh2Key
                    ? field with { IsVisible = field.IsVisible && (ModelConstants.HasThirtyTwoX(configuration.Model) || configuration.ThirtyTwoXEnabled) }
                : field.Id == OptionConstants.DreamcastCpuCycleRatioKey
                    || field.Id == OptionConstants.DreamcastDspKey
                    || field.Id == OptionConstants.AudioFilterKey
                    ? field with { UseRadioButtons = true }
                : field.Id == PointerConstants.PortKey(0) || field.Id == PointerConstants.PortKey(1)
                ? field with { ControllerPortNumber = field.Id == PointerConstants.PortKey(0) ? 1 : 2,
                    AppliesToControllerIds = PointerConstants.ControllerIds, AutomaticValue = PointerConstants.Automatic }
                : OptionConstants.HasDreamcastNetworkHelp(field.Id)
                    ? field with { DetailedExplanationResourceKey = field.ExplanationResourceKey, ExplanationResourceKey = null }
                : field.Id == OptionConstants.DcNetInterfaceKey
                    ? field with { Choices = field.Choices?.Select(choice => choice.Id.Length == 0
                        ? choice with { DisplayResourceKey = "Emulation.Controller.Automatic", InvariantDisplayValue = null }
                        : choice).ToArray() }
                : configuration.Model == ModelConstants.Dreamcast
                    && field.Id == OptionConstants.DreamcastRendererKey
                    ? field with
                    {
                        Value = field.Choices?.Any(choice => choice.Id == field.Value) == true
                            ? field.Value : nameof(PvrFrameBackend.Direct3D11)
                    }
                : OptionConstants.PlaceDreamcastExpansion(field)).ToArray()
        }).Select(block => configuration.Model == ModelConstants.Dreamcast && block.Tab == EmulationMachineTab.Ethernet
            ? block with { Fields = [.. block.Fields,
                new(OptionConstants.DcNetServerKey, block.Tab, block.Id, OptionConstants.DcNetServerLabel,
                    EmulationSettingsEditor.Text, configuration.Options?.GetValueOrDefault(OptionConstants.DcNetServerKey),
                    RequiresRestart: true),
                new(OptionConstants.DreamcastMacAddressKey, block.Tab, block.Id, DreamcastConfigurationConstants.NetworkMacLabel,
                    EmulationSettingsEditor.Text, DreamcastNetworkIdentity.Resolve(configuration),
                    RequiresRestart: true),
                new(OptionConstants.DreamcastEthernetSwitchKey, block.Tab, block.Id, "Emulation.Network.Value.Switch",
                    EmulationSettingsEditor.Text, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastEthernetSwitchKey),
                    RequiresRestart: true),
                new(OptionConstants.DreamcastNetworkModeKey, block.Tab, block.Id, "Emulation.Network.Transport",
                    EmulationSettingsEditor.Selection, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastNetworkModeKey) ?? string.Empty,
                    Choices: [
                        new(string.Empty, "Emulation.Controller.Automatic"),
                        new(nameof(EmulationNetworks.ConnectionMode.Disconnected), "Emulation.Value.Disabled"),
                        new(nameof(EmulationNetworks.ConnectionMode.Internal), "Emulation.Network.Value.InProcess"),
                        new(nameof(EmulationNetworks.ConnectionMode.Nat), "Emulation.Network.Value.Nat"),
                        new(nameof(EmulationNetworks.ConnectionMode.Bridge), OptionConstants.BridgeLabel),
                        new(nameof(EmulationNetworks.ConnectionMode.Tunnel), "Emulation.Network.Value.Tcp"),
                        new(OptionConstants.UdpTunnelMode, "Emulation.Network.Value.Udp")],
                    DetailedExplanationResourceKey: OptionConstants.NetworkTransportHelp,
                    RefreshSettingsOnChange: true, RequiresRestart: true),
                new(OptionConstants.DreamcastBridgeAdapterKey, block.Tab, block.Id, OptionConstants.BridgeLabel,
                    EmulationSettingsEditor.Selection, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastBridgeAdapterKey) ?? string.Empty,
                    Choices: IsDreamcastNetworkFieldVisible(OptionConstants.DreamcastBridgeAdapterKey, configuration)
                        ? [new(string.Empty, "Emulation.Value.Disabled"), .. EmulationNetworks.ListBridgeAdapters()
                            .Select(adapter => new EmulationSettingsChoice(adapter.Id, string.Empty, adapter.Name))]
                        : null,
                    RequiresRestart: true),
                new(OptionConstants.DreamcastDhcpServerKey, block.Tab, block.Id, OptionConstants.DhcpServerLabel,
                    EmulationSettingsEditor.Text, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastDhcpServerKey), RequiresRestart: true),
                new(OptionConstants.DreamcastTcpPeerKey, block.Tab, block.Id, OptionConstants.TcpPeerLabel,
                    EmulationSettingsEditor.Text, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastTcpPeerKey), RequiresRestart: true),
                new(OptionConstants.DreamcastBridgeDhcpKey, block.Tab, block.Id, OptionConstants.BridgeDhcpLabel,
                    EmulationSettingsEditor.Selection, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastBridgeDhcpKey)
                        ?? EmulationSettingConstants.Disabled,
                    Choices: [new(EmulationSettingConstants.Disabled, "Emulation.Value.Disabled"),
                        new(EmulationSettingConstants.Enabled, "Emulation.Value.Enabled")],
                    RefreshSettingsOnChange: true, RequiresRestart: true),
                new(OptionConstants.DreamcastBridgeIpv4Key, block.Tab, block.Id, OptionConstants.BridgeIpv4Label,
                    EmulationSettingsEditor.Text, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastBridgeIpv4Key), RequiresRestart: true),
                new(OptionConstants.DreamcastBridgeGatewayKey, block.Tab, block.Id, "Emulation.Network.Value.Gateway",
                    EmulationSettingsEditor.IPv4, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastBridgeGatewayKey), RequiresRestart: true),
                new(OptionConstants.DreamcastTcpListenKey, block.Tab, block.Id, OptionConstants.TcpListenLabel,
                    EmulationSettingsEditor.Text, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastTcpListenKey), RequiresRestart: true),
                new(OptionConstants.DreamcastUdpLocalKey, block.Tab, block.Id, OptionConstants.UdpLocalLabel,
                    EmulationSettingsEditor.Text, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastUdpLocalKey), RequiresRestart: true),
                new(OptionConstants.DreamcastUdpPeerKey, block.Tab, block.Id, OptionConstants.UdpPeerLabel,
                    EmulationSettingsEditor.Text, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastUdpPeerKey), RequiresRestart: true),
                new(OptionConstants.DreamcastDhcpFirstKey, block.Tab, block.Id, OptionConstants.DhcpFirstLabel,
                    EmulationSettingsEditor.Text, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastDhcpFirstKey), RequiresRestart: true),
                new(OptionConstants.DreamcastDhcpLastKey, block.Tab, block.Id, OptionConstants.DhcpLastLabel,
                    EmulationSettingsEditor.Text, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastDhcpLastKey), RequiresRestart: true),
                new EmulationSettingsField(OptionConstants.DreamcastDhcpReservationsKey, block.Tab, block.Id, OptionConstants.DhcpReservationsLabel,
                    EmulationSettingsEditor.Text, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastDhcpReservationsKey),
                    DetailedExplanationResourceKey: OptionConstants.DhcpReservationsSyntax, RequiresRestart: true) { IsMultiline = true },
                new(OptionConstants.DreamcastDnsServerKey, block.Tab, block.Id, OptionConstants.DnsServerLabel,
                    EmulationSettingsEditor.IPv4, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastDnsServerKey), RequiresRestart: true),
                new(OptionConstants.DreamcastGatewayKey, block.Tab, block.Id, "Emulation.Network.Value.Gateway",
                    EmulationSettingsEditor.Text, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastGatewayKey), RequiresRestart: true),
                new EmulationSettingsField(OptionConstants.DreamcastNatForwardsKey, block.Tab, block.Id, OptionConstants.NatForwardsLabel,
                    EmulationSettingsEditor.Text, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastNatForwardsKey),
                    DetailedExplanationResourceKey: OptionConstants.NatForwardsSyntax, RequiresRestart: true) { IsMultiline = true }] }
            : block)
        .Select(block => configuration.Model == ModelConstants.Dreamcast && block.Tab == EmulationMachineTab.Ethernet
            ? block with { Fields = block.Fields.Select(field => field with
                {
                    IsVisible = field.IsVisible && IsDreamcastNetworkFieldVisible(field.Id, configuration),
                    RefreshSettingsOnChange = field.RefreshSettingsOnChange
                        || field.Id is OptionConstants.EmulateBbaKey or OptionConstants.UseDcNetKey
                }).ToArray() }
            : block)
        .SelectMany(block => configuration.Model == ModelConstants.Dreamcast && block.Tab == EmulationMachineTab.Ethernet
            ? GroupDreamcastNetworkFields(block) : [block])
        .Concat(configuration.Model == ModelConstants.Sf7000 ? [DescribeSf7000Printer(configuration)] : []).ToArray();

    private static IEnumerable<EmulationSettingsBlock> GroupDreamcastNetworkFields(EmulationSettingsBlock block)
    {
        static bool IsHardwareChoice(EmulationSettingsField field) =>
            field.Id is OptionConstants.EmulateBbaKey or OptionConstants.DreamcastModemRevisionKey or OptionConstants.DreamcastNetworkModeKey;

        yield return block with { Fields = block.Fields.Where(IsHardwareChoice).ToArray() };

        var transport = block.Fields.Where(field => !IsHardwareChoice(field)).ToArray();
        if (!transport.Any(field => field.IsVisible)) yield break;

        string id = block.Id + ".transport";
        yield return block with
        {
            Id = id,
            TitleResourceKey = transport.Any(field => field.Id == OptionConstants.DreamcastMacAddressKey && field.IsVisible)
                ? "Emulation.Network.Value.Ethernet" : "Emulation.Network.Value.Modem",
            Fields = transport.Select(field => field with { BlockId = id }).ToArray()
        };
    }

    private static bool IsDreamcastNetworkFieldVisible(string id, MachineConfiguration configuration)
    {
        string? Option(string key) => configuration.Options?.GetValueOrDefault(key);
        if (id == OptionConstants.EmulateBbaKey) return true;
        var bba = Option(OptionConstants.EmulateBbaKey);
        if (bba != EmulationSettingConstants.Enabled && !string.Equals(bba, bool.TrueString, StringComparison.OrdinalIgnoreCase))
            return id is OptionConstants.UseDcNetKey or OptionConstants.DcNetInterfaceKey or OptionConstants.DreamcastModemRevisionKey
                || id == OptionConstants.DcNetServerKey && Option(OptionConstants.UseDcNetKey) != EmulationSettingConstants.Disabled;

        if (id == OptionConstants.DreamcastNetworkModeKey) return true;
        var mode = Option(OptionConstants.DreamcastNetworkModeKey);
        bool automatic = string.IsNullOrWhiteSpace(mode);
        bool namedSwitch = !string.IsNullOrWhiteSpace(Option(OptionConstants.DreamcastEthernetSwitchKey));
        if (automatic)
        {
            if (!string.IsNullOrWhiteSpace(Option(OptionConstants.DreamcastBridgeAdapterKey)))
                mode = nameof(EmulationNetworks.ConnectionMode.Bridge);
            else if (!string.IsNullOrWhiteSpace(Option(OptionConstants.DreamcastTcpPeerKey))
                || !string.IsNullOrWhiteSpace(Option(OptionConstants.DreamcastTcpListenKey)))
                mode = nameof(EmulationNetworks.ConnectionMode.Tunnel);
            else if (namedSwitch)
                mode = string.IsNullOrWhiteSpace(Option(OptionConstants.DreamcastGatewayKey))
                    ? nameof(EmulationNetworks.ConnectionMode.Internal) : nameof(EmulationNetworks.ConnectionMode.Nat);
        }

        if (mode == nameof(EmulationNetworks.ConnectionMode.Disconnected)) return false;
        bool bridgeDhcp = Option(OptionConstants.DreamcastBridgeDhcpKey) == EmulationSettingConstants.Enabled;
        return id switch
        {
            OptionConstants.DreamcastUdpLocalKey or OptionConstants.DreamcastUdpPeerKey => mode == OptionConstants.UdpTunnelMode,
            OptionConstants.DreamcastTcpPeerKey or OptionConstants.DreamcastTcpListenKey =>
                mode == nameof(EmulationNetworks.ConnectionMode.Tunnel),
            OptionConstants.DreamcastBridgeAdapterKey or OptionConstants.DreamcastBridgeDhcpKey =>
                mode == nameof(EmulationNetworks.ConnectionMode.Bridge),
            OptionConstants.DreamcastBridgeIpv4Key or OptionConstants.DreamcastBridgeGatewayKey =>
                !bridgeDhcp && mode == nameof(EmulationNetworks.ConnectionMode.Bridge),
            OptionConstants.DreamcastDhcpServerKey or OptionConstants.DreamcastDhcpFirstKey or OptionConstants.DreamcastDhcpLastKey
                or OptionConstants.DreamcastDhcpReservationsKey or OptionConstants.DreamcastDnsServerKey =>
                mode is nameof(EmulationNetworks.ConnectionMode.Internal) or nameof(EmulationNetworks.ConnectionMode.Nat),
            OptionConstants.DreamcastGatewayKey => mode == nameof(EmulationNetworks.ConnectionMode.Nat) || automatic && namedSwitch,
            OptionConstants.DreamcastNatForwardsKey => mode == nameof(EmulationNetworks.ConnectionMode.Nat),
            OptionConstants.DcNetInterfaceKey => string.IsNullOrWhiteSpace(mode) || mode == nameof(EmulationNetworks.ConnectionMode.Nat),
            OptionConstants.UseDcNetKey => string.IsNullOrWhiteSpace(mode),
            OptionConstants.DcNetServerKey => string.IsNullOrWhiteSpace(mode) && Option(OptionConstants.UseDcNetKey) != EmulationSettingConstants.Disabled,
            _ => true
        };
    }

    public override Task<MachineConfiguration> PrepareRuntimeConfigurationAsync(MachineConfiguration configuration, string conversionDirectory) =>
        base.PrepareRuntimeConfigurationAsync(DreamcastNetworkIdentity.ForPersistence(configuration), conversionDirectory);

    private static EmulationSettingsBlock DescribeSf7000Printer(MachineConfiguration configuration)
    {
        const string block = "sf7000.centronics";
        const EmulationMachineTab tab = EmulationMachineTab.General;
        return new(block, tab, "Emulation.Sega.Sf7000.Centronics",
        [
            new(Sf7000PrintFile.DirectoryOption, tab, block, "Read.Folder", EmulationSettingsEditor.DirectoryPath,
                configuration.Options?.GetValueOrDefault(Sf7000PrintFile.DirectoryOption) ?? Sf7000PrintFile.DefaultDirectory)
        ]);
    }
    public override bool TryHandleHostCommand(IReadOnlyList<string> arguments, out int exitCode) { exitCode = 0; return false; }
    public override ValueTask<EmulationEmulatorInstallation> GetInstallationAsync(EmulatorManagementContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(new EmulationEmulatorInstallation(Definition, CoreConstants.Version) { CanSearchReleases = false });
    }
    public override ValueTask<IReadOnlyList<EmulationEmulatorRelease>> FindReleasesAsync(EmulatorManagementContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult<IReadOnlyList<EmulationEmulatorRelease>>([]);
    }
    public override ValueTask<string> InstallAsync(EmulatorManagementContext context, EmulationEmulatorRelease release, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        progress?.Report(1);
        return ValueTask.FromResult(typeof(MachineFactory).Assembly.Location);
    }
    public override ValueTask<string?> FindInstalledCorePathAsync(EmulatorManagementContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult<string?>(typeof(MachineFactory).Assembly.Location);
    }
    public override Machine Create(MachineConfiguration configuration, EmulatorCreationContext context)
    {
        MachineConfiguration configured = Configure(configuration.EnsureId());
        Guid id = Guid.NewGuid();
        string session = Path.Combine(context.SessionsDirectory, id.ToString(ConfigurationStoreConstants.MachineIdentifierFormat));
        string? saveDirectory = context.SaveDirectoryResolver?.Invoke(configured);
        ManagedCore? core = null;
        bool transferred = false;
        try
        {
            core = new();
            Machine machine = new(id, configured, core, configured.Media ?? [], session, saveDirectory: saveDirectory,
                inputMapper: this, audioOutputFactory: context.AudioOutputFactory, runtimePolicy: this);
            transferred = true;
            return machine;
        }
        finally { if (!transferred) core?.Dispose(); }
    }
    public override bool SupportsPointer(MachineConfiguration configuration) => true;
}
