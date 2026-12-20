using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Functions;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;
using DiskConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.DiskConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelA;

internal sealed partial class BbcMicroModelABoard
{
    internal static BbcMicroModelABoard Create(MachineConfiguration configuration)
    {
        var network = NetworkFunctions.Read(configuration);
        var chips = SidewaysExpansionFunctions.ChipBanks(configuration);
        var basic = chips.TryGetValue(SidewaysExpansionFunctions.NativeBank(configuration, DiskConstants.BasicBank), out var programmedBasic)
            ? programmedBasic
            : FirmwareFunctions.Read(configuration, EmulatorConstants.BasicFirmware);
        var mos = FirmwareFunctions.Read(configuration, EmulatorConstants.SystemFirmware);
        MemoryExtensionFunctions.ValidateMos(configuration, mos);
        return new BbcMicroModelABoard(mos, basic,
            BbcMicroMemoryFunctions.MainBytes(configuration),
            FirmwareFunctions.Read(configuration, EmulatorConstants.CharacterFirmware),
            StorageFunctions.HasInterface(configuration),
            FirmwareFunctions.OptionRoms(configuration, chips),
            StorageFunctions.UsesWd1770(configuration),
            StorageFunctions.HasWinchester(configuration),
            network.Enabled, network.Station, network.CyclesPerByte,
            MemoryExtensionFunctions.Read(configuration), SidewaysExpansionFunctions.Read(configuration),
            expandedIo: ModelAIoFunctions.UserPort(configuration),
            videoStandard: VideoStandardFunctions.Resolve(configuration),
            userPortPointer: PointerInputFunctions.Connected(configuration),
            analogInterface: ModelAIoFunctions.AnalogPort(configuration))
        {
            Video =
            {
                Monochrome = configuration.Options.GetValueOrDefault(EmulatorConstants.VideoOutput, EmulatorConstants.UhfOutput)
                    == EmulatorConstants.MonochromeOutput
            }
        };
    }
}
