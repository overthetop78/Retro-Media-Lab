using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private byte _dmaStatusRead;

    private uint ReadDmaOperation()
    {
        _dmaStatusRead = (byte)(_io[0x1b3] & 6);
        return (uint)(_io[0x1b3] & 15);
    }

    private void WriteDmaOperation(uint value)
    {
        if (!UseDmaTiming)
        {
            SetIo32(Sh7095Constants.DmaOperationRegisterOffset, value & 15);
            CompleteImmediateDma();
            return;
        }

        // AE/NMIF can only be cleared after reading them set (manual 9.2.7).
        byte flags = (byte)((_io[0x1b3] & 6) & ~(~value & _dmaStatusRead));
        _io[0x1b3] = (byte)(flags | (value & 9));
        _dmaStatusRead &= flags;
        if ((value & 1) == 0) _dreqEdgePending = _dreqEdgeBurst = 0;
    }
    private static bool IsDmaChannelRegister(uint address) => address is >= 0xffffff80 and <= 0xffffff9c && (address & 3) == 0;

    private uint ReadDmaChannelRegister(uint address)
    {
        int offset = (int)(address & 511); uint value = Io32(offset);
        if ((offset & 15) == 8) return value & 0x00ffffff;
        if ((offset & 15) != 12) return value;
        int bit = 1 << ((offset - 0x180) >> 4);
        if ((value & 2) != 0) _dmaTransferEndRead |= (byte)bit;
        else _dmaTransferEndRead &= (byte)~bit;
        return value & 0xffff;
    }

    private void WriteDmaChannelRegister(uint address, uint value)
    {
        int offset = (int)(address & 511);
        if (!UseDmaTiming)
        {
            if ((offset & 15) == 8) value &= 0x00ffffff;
            else if ((offset & 15) == 12) value &= 0xffff;
            SetIo32(offset, value);
            if ((offset & 15) == 12 && (value & 3) == 1) CompleteImmediateDma();
            UpdateInterrupt();
            return;
        }
        if ((offset & 15) == 8) value &= 0x00ffffff;
        else if ((offset & 15) == 12)
        {
            int bit = 1 << ((offset - 0x180) >> 4);
            if ((value & 1) == 0) { _dreqEdgePending &= (byte)~bit; _dreqEdgeBurst &= (byte)~bit; }
            uint end = Io32(offset) & 2;
            if ((_dmaTransferEndRead & bit) != 0 && (value & 2) == 0) end = 0;
            value = (value & 0xfffd) | end;
            if (end == 0) _dmaTransferEndRead &= (byte)~bit;
        }
        SetIo32(offset, value); UpdateInterrupt();
    }

}
