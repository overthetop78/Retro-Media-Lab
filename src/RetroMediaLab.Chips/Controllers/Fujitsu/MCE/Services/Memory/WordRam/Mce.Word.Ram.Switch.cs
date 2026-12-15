using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void SwitchWordRam(byte mode)
    {
        unchecked
        {
            ArrayPointer<ushort> ptr1 = new ArrayPointer<byte>(_wordRam2M).Cast<ushort>();
            ArrayPointer<ushort> ptr2 = _wordRam[(0)].Cast<ushort>();
            ArrayPointer<ushort> ptr3 = _wordRam[(1)].Cast<ushort>();
            if (((unchecked((int)(mode)) & 4) != 0))
            {
                for (int i = 0; (i < WordRamInterleavedWords); i++)
                {
                    (ptr2++)[0] = (ptr1++)[0];
                    (ptr3++)[0] = (ptr1++)[0];
                }

                _bus.ApplyMemoryMapping(MceMemoryMapping.MainWordRam1MDirect);
                _bus.ApplyMemoryMapping(MceMemoryMapping.SubWordRam1MDirect);
            }
            else
            {
                for (int i = 0; (i < WordRamInterleavedWords); i++)
                {
                    (ptr1++)[0] = (ptr2++)[0];
                    (ptr1++)[0] = (ptr3++)[0];
                }

                _bus.ApplyMemoryMapping(MceMemoryMapping.MainWordRam2MAddress);
                _bus.ApplyMemoryMapping(MceMemoryMapping.SubWordRamOpenBus);
            }
        }
    }
}
