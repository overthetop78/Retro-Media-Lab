using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Functions;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus128;

internal sealed partial class BbcMicroModelBPlus128Board
{
    internal static BbcMicroModelBPlus128Board Create(MachineConfiguration configuration)
    {
        var network = NetworkFunctions.Read(configuration);
        var chips = SidewaysExpansionFunctions.ChipBanks(configuration);
        var basic = FirmwareFunctions.Read(configuration, EmulatorConstants.BasicFirmware);
        var mos = FirmwareFunctions.Read(configuration, EmulatorConstants.SystemFirmware);
        MemoryExtensionFunctions.ValidateMos(configuration, mos);
        return new BbcMicroModelBPlus128Board(mos, basic,
            BbcMicroMemoryFunctions.MainBytes(configuration),
            FirmwareFunctions.Read(configuration, EmulatorConstants.CharacterFirmware),
            StorageFunctions.HasInterface(configuration),
            FirmwareFunctions.OptionRoms(configuration, chips),
            StorageFunctions.UsesWd1770(configuration),
            StorageFunctions.HasWinchester(configuration),
            network.Enabled, network.Station, network.CyclesPerByte,
            MemoryExtensionFunctions.Read(configuration), SidewaysExpansionFunctions.Read(configuration),
            expandedIo: true,
            videoStandard: VideoStandardFunctions.Resolve(configuration),
            userPortPointer: PointerInputFunctions.Connected(configuration),
            analogInterface: null)
        {
            Video =
            {
                Monochrome = configuration.Options.GetValueOrDefault(EmulatorConstants.VideoOutput, EmulatorConstants.UhfOutput)
                    == EmulatorConstants.MonochromeOutput
            }
        };
    }
}
