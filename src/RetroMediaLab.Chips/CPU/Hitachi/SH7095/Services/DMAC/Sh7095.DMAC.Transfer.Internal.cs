namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    // Table 9.7 excludes DMAC, BSC and UBC from on-chip DMA targets.
    private static bool IsInternalDmaAddress(uint address) => address is >= 0xfffffe00 and < 0xffffff40;

    private uint InternalDmaSourceAddress => unchecked(_dmaTransaction.Source
        + (_dmaTransaction.Size == 16 ? (uint)_dmaTransaction.WordsRead * 4 : 0));

    private uint ReadInternalDmaData()
    {
        uint address = InternalDmaSourceAddress;
        if (address == 0xfffffe05 && _dmaTransaction.Size == 1) return ReadSerialDmaData();
        return _dmaTransaction.Size switch { 1 => Read8(address), 2 => Read16(address), _ => Read32(address) };
    }

    private void WriteInternalDmaData(uint data)
    {
        uint address = _dmaTransaction.Destination;
        switch (_dmaTransaction.Size)
        {
            case 1:
                if (address == 0xfffffe03) WriteSerialDmaData((byte)data);
                else Write8(address, (byte)data);
                break;
            case 2: Write16(address, (ushort)data); break;
            default: Write32(address, data); break;
        }
    }
}
