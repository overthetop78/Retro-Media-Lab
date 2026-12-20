using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;

internal interface ISegaComputer : ISegaMachine
{
    IReadOnlySet<EmulationKey> Keys { get; set; }
    EmulationTapeState TapeState { get; }
    IReadOnlySet<EmulationTapeCommand> TapeCommands { get; }
    void InsertTape(EmulationTapeSignal signal);
    void EjectTape();
    void ExecuteTape(EmulationTapeCommand command);
}
