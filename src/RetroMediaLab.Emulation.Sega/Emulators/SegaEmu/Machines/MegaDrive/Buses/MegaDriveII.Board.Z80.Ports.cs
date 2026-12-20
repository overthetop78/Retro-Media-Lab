namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaDrive;

internal sealed partial class MegaDriveIIMachine
{
    private int Z80ProgramCounter => _z80.ProgramCounterWord;
    private int Z80StackPointer { get => _z80.StackPointerWord; set => _z80.StackPointerWord = value; }
    private int Z80Hl { get => _z80.HlWord; set => _z80.HlWord = value; }
    private int Z80RefreshCounter { get => _z80.RefreshCounter; set => _z80.RefreshCounter = value; }
    private int Z80IrqState { get => _z80.IrqLineState; set => _z80.IrqLineState = value; }
    private uint Z80Cycles { get => _z80.Cycles; set => _z80.Cycles = value; }
}
