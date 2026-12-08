namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private static bool MatchBreakCycle(ushort control, bool peripheral, bool instruction, bool write, int size)
    {
        int origin = peripheral ? 0x80 : 0x40;
        int access = instruction ? 0x10 : 0x20;
        int direction = write ? 0x08 : 0x04;
        if ((control & origin) == 0 || (control & access) == 0 || (control & direction) == 0) return false;
        int operand = control & 3;
        return operand == 0 || operand == (size switch { 1 => 1, 2 => 2, 4 => 3, _ => -1 });
    }
}
