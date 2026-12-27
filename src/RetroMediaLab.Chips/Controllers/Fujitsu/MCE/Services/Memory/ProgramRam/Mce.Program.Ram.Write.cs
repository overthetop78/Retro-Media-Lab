using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public int ProgramWriteProtectionLength => _registers[MemoryControlRegister].High << ProgramRamProtectionShift;

    public void WriteProgramByte(uint address, uint data)
    {
        unchecked
        {
            address &= ProgramRamByteMask;
            if (address >= (uint)ProgramWriteProtectionLength)
                _programRam[(int)(address ^ ProgramRamByteOrderXor)] = (byte)data;
        }
    }

    public void WriteProgramWord(uint address, uint data)
    {
        unchecked
        {
            address &= ProgramRamWordMask;
            if (address >= (uint)ProgramWriteProtectionLength)
                (new ArrayPointer<byte>(_programRam) + (int)address).Cast<ushort>()[0] = (ushort)data;
        }
    }
}
