using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using Acb4000FieldConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FieldConstants;
using Acb4000FormatConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatConstants;
using Acb4000ParameterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ParameterConstants;
using Acb4000PhysicalParameterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000PhysicalParameterConstants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;
using Acb4000FormatSequencerConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatSequencerConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000FormatChannel
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required byte[] map { get; init; }
        public required byte[] parameterFlags { get; init; }
        public required int parameterFlagCount { get; init; }
        public required Acb4000FormatChannelPhase phase { get; init; }
        public required int slots { get; init; }
        public required int slot { get; init; }
        public required uint firstAddress { get; init; }
        public required byte defectCount { get; init; }
        public required bool publishedGate { get; init; }
        public required bool nativeData { get; init; }
    }
}
