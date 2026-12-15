namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed partial class Smpc
{
    public byte ReadByte(uint address)
    {
        address &= RegisterAddressMask;
        if ((address & RegisterOddAddressBit) == 0)
            return 0;
        if (address is Port1Address or Port2Address)
            UpdateDirectPort((int)((address - Port1Address) >> RegisterByteShift));
        return address switch
        {
            >= OutputAddressStart and <= StatusAddress => _state.Registers[address >> RegisterByteShift],
            StatusFlagAddress => _state.StatusFlag,
            Port1Address or Port2Address => _state.Registers[address >> RegisterByteShift],
            _ => 0
        };
    }

    public ushort ReadWord(uint address) => 0;
    public uint ReadLong(uint address) => 0;
}
