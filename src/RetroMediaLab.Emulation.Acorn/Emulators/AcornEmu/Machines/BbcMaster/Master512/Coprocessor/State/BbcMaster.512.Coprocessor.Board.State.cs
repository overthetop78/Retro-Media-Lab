using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Master512.Coprocessor.Constants;
using RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Contracts;
using RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using System.Collections.Concurrent;
using System.Threading;
using System.Runtime.ExceptionServices;
using Master512BoardContextConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Master512.Coprocessor.Constants.Master512BoardContextConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Master512.Coprocessor.Services;

internal sealed partial class Master512Board
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required byte[] Refresh { get; init; }
        public required byte[] Ram { get; init; }
        public required byte[] Rom { get; init; }
        public required byte[] Cpu { get; init; }
        public required long Target { get; init; }
    }
}
