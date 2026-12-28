using System.Buffers;
using System.IO;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Interfaces;
using RetroMediaLab.Emulation.Interfaces;
using WinchesterStorageContextConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Constants.WinchesterStorageContextConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Services;

internal sealed partial class WinchesterStorage
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required int Cylinder { get; init; }
        public required int Head { get; init; }
        public required bool physicalSignals { get; init; }
    }
}
