using System.IO;
using RetroMediaLab.Emulation.Sega.Emulators.Common.Interop.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.Common.Interop.Factories;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;
using RetroMediaLab.Network;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Factories;

internal sealed class MachineFactory : CoreMachineFactory, IEmulatorCapabilities, IEmulatorMachineDefaults
{
    bool IEmulatorCapabilities.SupportsNoContent => true;
    public override Emulator Emulator => Emulator.SegaEmu;
    public bool IsDefaultFor(string machineId) => machineId is ModelConstants.MasterSystemII or ModelConstants.MegaDriveII or ModelConstants.MegaCdSecond;
    protected override CoreDefinition CoreDefinition => CoreConstants.Definition;
    public override IReadOnlyList<EmulationSettingsBlock> DescribeSettings(MachineConfiguration configuration, EmulatorManagementContext? context = null) =>
        base.DescribeSettings(configuration, context).Select(block => block with
        {
            Fields = block.Fields.Select(field => field.Id == PointerConstants.PortKey(0) || field.Id == PointerConstants.PortKey(1)
                ? field with { ControllerPortNumber = field.Id == PointerConstants.PortKey(0) ? 1 : 2,
                    AppliesToControllerIds = PointerConstants.ControllerIds, AutomaticValue = PointerConstants.Automatic }
                : OptionConstants.HasDreamcastNetworkHelp(field.Id)
                    ? field with { DetailedExplanationResourceKey = field.ExplanationResourceKey, ExplanationResourceKey = null }
                : field.Id == OptionConstants.DcNetInterfaceKey
                    ? field with { Choices = field.Choices?.Select(choice => choice.Id.Length == 0
                        ? choice with { DisplayResourceKey = "Emulation.Controller.Automatic", InvariantDisplayValue = null }
                        : choice).ToArray() }
                : OptionConstants.PlaceDreamcastExpansion(field)).ToArray()
        }).Select(block => configuration.Model == ModelConstants.Dreamcast && block.Tab == EmulationMachineTab.Ethernet
            ? block with { Fields = [.. block.Fields,
                new(OptionConstants.DcNetServerKey, block.Tab, block.Id, "DCNet",
                    EmulationSettingsEditor.Text, configuration.Options?.GetValueOrDefault(OptionConstants.DcNetServerKey),
                    RequiresRestart: true),
                new(OptionConstants.DreamcastMacAddressKey, block.Tab, block.Id, DreamcastNetworkIdentity.MacLabel,
                    EmulationSettingsEditor.Text, DreamcastNetworkIdentity.Resolve(configuration),
                    RequiresRestart: true),
                new(OptionConstants.DreamcastEthernetSwitchKey, block.Tab, block.Id, "Emulation.Network.Value.Switch",
                    EmulationSettingsEditor.Text, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastEthernetSwitchKey),
                    RequiresRestart: true),
                new(OptionConstants.DreamcastBridgeAdapterKey, block.Tab, block.Id, OptionConstants.BridgeLabel,
                    EmulationSettingsEditor.Selection, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastBridgeAdapterKey) ?? string.Empty,
                    Choices: [new(string.Empty, "Emulation.Value.Disabled"), .. EmulationNetworks.ListBridgeAdapters()
                        .Select(adapter => new EmulationSettingsChoice(adapter.Id, string.Empty, adapter.Name))],
                    RequiresRestart: true),
                new(OptionConstants.DreamcastDhcpServerKey, block.Tab, block.Id, OptionConstants.DhcpServerLabel,
                    EmulationSettingsEditor.Text, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastDhcpServerKey), RequiresRestart: true),
                new(OptionConstants.DreamcastDhcpFirstKey, block.Tab, block.Id, OptionConstants.DhcpFirstLabel,
                    EmulationSettingsEditor.Text, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastDhcpFirstKey), RequiresRestart: true),
                new(OptionConstants.DreamcastDhcpLastKey, block.Tab, block.Id, OptionConstants.DhcpLastLabel,
                    EmulationSettingsEditor.Text, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastDhcpLastKey), RequiresRestart: true),
                new(OptionConstants.DreamcastDnsServerKey, block.Tab, block.Id, OptionConstants.DnsServerLabel,
                    EmulationSettingsEditor.IPv4, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastDnsServerKey), RequiresRestart: true),
                new(OptionConstants.DreamcastGatewayKey, block.Tab, block.Id, "Emulation.Network.Value.Gateway",
                    EmulationSettingsEditor.Text, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastGatewayKey), RequiresRestart: true),
                new EmulationSettingsField(OptionConstants.DreamcastNatForwardsKey, block.Tab, block.Id, OptionConstants.NatForwardsLabel,
                    EmulationSettingsEditor.Text, configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastNatForwardsKey),
                    DetailedExplanationResourceKey: OptionConstants.NatForwardsSyntax, RequiresRestart: true) { IsMultiline = true }] }
            : block)
        .Concat(configuration.Model == ModelConstants.Sf7000 ? [DescribeSf7000Printer(configuration)] : []).ToArray();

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
