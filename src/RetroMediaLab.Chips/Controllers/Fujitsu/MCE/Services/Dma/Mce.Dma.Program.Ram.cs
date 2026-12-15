using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void DmaProgramRam(uint length)
    {
        unchecked
        {
            ushort data = default;
            uint words = (length >> 1);
            ushort src_index = unchecked((ushort)((unchecked((int)(CdcDataAddress.Word)) & 16382)));
            uint dst_index = unchecked((uint)(((unchecked((int)(_registers[((10 >> 1))].Word)) << 3) & 524286)));
            _registers[((10 >> 1))].Word += unchecked((ushort)((words >> 2)));
            CdcDataAddress.Word += unchecked((ushort)((words << 1)));
            while (((words--) != 0))
            {
                data = unchecked((ushort)(((unchecked((int)(CdcRam[(int)(src_index)])) << 8) | unchecked((int)(CdcRam[((unchecked((int)(src_index)) + 1))])))));
                (new ArrayPointer<byte>(_programRam) + unchecked((int)(dst_index))).Cast<ushort>()[0] = data;
                src_index = unchecked((ushort)(((unchecked((int)(src_index)) + 2) & 16382)));
                dst_index = ((dst_index + unchecked((uint)(2))) & ProgramRamWordMask);
            }
        }
    }
}
