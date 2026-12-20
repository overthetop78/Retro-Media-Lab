using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services;
internal sealed partial class Sf7000Machine
{
    IReadOnlySet<EmulationKey> ISegaComputer.Keys { get => Keys; set => Keys = value; }
    public EmulationTapeState TapeState => Cassette.State;
    public IReadOnlySet<EmulationTapeCommand> TapeCommands => Cassette.Commands;

    public void InsertTape(EmulationTapeSignal signal) => Cassette.Insert(signal);
    public void EjectTape() => Cassette.Eject();
    public void ExecuteTape(EmulationTapeCommand command) => Cassette.Execute(command, MasterClock);
}
