namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    // Table 9.7 excludes DMAC, BSC and UBC from on-chip DMA targets.
    private static bool IsInternalDmaAddress(uint address) => address is >= 0xfffffe00 and < 0xffffff40;

    private static bool IsForbiddenInternalDmaAddress(uint address) => address >= 0xfffffe00 && !IsInternalDmaAddress(address);

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private bool ForbiddenDmaChannel(int channel)
    {
        int offset = 0x180 + (channel << 4);
        if ((_io[offset + 15] & 8) != 0) return false; // Single addressing ignores one register.
        if (_io[offset] != 0xff && _io[offset + 4] != 0xff) return false;
        uint source = Io32(offset), destination = Io32(offset + 4);
        if (IsForbiddenInternalDmaAddress(source) || IsForbiddenInternalDmaAddress(destination)) return true;
        if ((_io[offset + 14] & 12) != 12) return false;
        if (IsForbiddenInternalDmaAddress(unchecked(source + 12))) return true;
        uint count = Io32(offset + 8) & 0xffffff;
        uint distance = (count == 0 ? 3 : Math.Min(4u, count) - 1) * 4;
        int mode = _io[offset + 14] >> 6;
        uint last = mode == 1 ? unchecked(destination + distance) : mode == 2 ? unchecked(destination - distance) : destination;
        return IsForbiddenInternalDmaAddress(last);
    }

    private ulong InternalDmaDeadline(bool write)
    {
        uint address = write ? _dmaTransaction.Destination : InternalDmaSourceAddress;
        return address is >= 0xffffff00 and < 0xffffff20
            ? Math.Max(Ticks + 1, _divisionCompletesAt) : Ticks + 1;
    }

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
