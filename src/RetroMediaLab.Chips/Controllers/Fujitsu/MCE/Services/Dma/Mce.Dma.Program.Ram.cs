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
            ushort src_index = unchecked((ushort)((unchecked((int)(CdcDataAddress.Word)) & CdcWindowWordMask)));
            uint dst_index = unchecked((uint)(((unchecked((int)(_registers[TransferAddressRegister].Word)) << 3) & unchecked((int)ProgramRamWordMask))));
            _registers[TransferAddressRegister].Word += unchecked((ushort)((words >> 2)));
            CdcDataAddress.Word += unchecked((ushort)((words << 1)));
            if (words == 0)
                return;
            ArrayPointer<byte> source = CdcRam;
            ArrayPointer<ushort> destination = new ArrayPointer<byte>(_programRam).Cast<ushort>();
            while (((words--) != 0))
            {
                data = unchecked((ushort)(((unchecked((int)(source[(int)(src_index)])) << 8) | unchecked((int)(source[((unchecked((int)(src_index)) + 1))])))));
                destination[unchecked((int)(dst_index >> 1))] = data;
                src_index = unchecked((ushort)(((unchecked((int)(src_index)) + 2) & CdcWindowWordMask)));
                dst_index = ((dst_index + unchecked((uint)(2))) & ProgramRamWordMask);
            }
        }
    }
}
