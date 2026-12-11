

namespace RetroMediaLab.Chips.Controllers.Sega.SMPC;


public sealed partial class Smpc
{

    public byte ReadByte(uint address) => _state.Registers[(address & 0x7F) >> 1];

    public ushort ReadWord(uint address) => 0;

    public uint ReadLong(uint address) => 0;
}
