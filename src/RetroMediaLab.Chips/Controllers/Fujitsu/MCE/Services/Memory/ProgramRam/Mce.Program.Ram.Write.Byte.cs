namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void WriteProgramByte(uint address, uint data)
    {
        unchecked
        {
            address &= ProgramRamByteMask;
            if ((address >= unchecked((uint)((unchecked((int)(_registers[((2 >> 1))].High)) << 9)))))
            {
                _programRam[(int)((address ^ unchecked((uint)(1))))] = unchecked((byte)((data & unchecked((uint)(255)))));
                return;
            }
        }
    }
}
