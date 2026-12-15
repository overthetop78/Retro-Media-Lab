using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void WriteProgramWord(uint address, uint data)
    {
        unchecked
        {
            address &= ProgramRamWordMask;
            if ((address >= unchecked((uint)((unchecked((int)(_registers[((2 >> 1))].High)) << 9)))))
            {
                (new ArrayPointer<byte>(_programRam) + unchecked((int)(address))).Cast<ushort>()[0] = unchecked((ushort)(data));
                return;
            }
        }
    }
}
