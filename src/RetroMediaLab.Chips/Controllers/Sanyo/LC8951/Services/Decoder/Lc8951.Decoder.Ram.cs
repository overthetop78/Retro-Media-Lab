namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private void LoadDecoderBlock(ushort pointer)
    {
        byte[] sector = _decoderSector ??= new byte[RawSectorSize];
        int start = (pointer - SectorHeaderOffset) & BufferAddressMask;
        int first = Math.Min(RawSectorSize, BufferCapacity - start);
        cdc.ram.AsSpan(start, first).CopyTo(sector);
        if (first < RawSectorSize)
            cdc.ram.AsSpan(0, RawSectorSize - first).CopyTo(sector.AsSpan(first));
    }

    private void StoreDecoderBlock(ushort pointer, ReadOnlySpan<byte> sector)
    {
        int start = (pointer - SectorHeaderOffset) & BufferAddressMask;
        sector.CopyTo(cdc.ram.AsSpan(start, RawSectorSize));
        int overflow = start + RawSectorSize - BufferCapacity;
        if (overflow > 0)
            cdc.ram.AsSpan(BufferCapacity, overflow).CopyTo(cdc.ram);
    }

    private void LoadDecoderErasures(ushort pointer, Span<byte> errors)
    {
        errors.Clear();
        if (_erasureRam is not { } ram) return;
        int start = (pointer - SectorHeaderOffset) & BufferAddressMask;
        for (int i = 0; i < RawSectorSize; i++)
        {
            int address = (start + i) & BufferAddressMask;
            if ((ram[address >> ByteIndexShift] & (1 << (address & ByteBitMask))) != 0)
                errors[i >> ByteIndexShift] |= (byte)(1 << (i & ByteBitMask));
        }
    }

    private void StoreDecoderErasures(ushort pointer, ReadOnlySpan<byte> errors)
    {
        byte[] ram = _erasureRam ??= new byte[ErasureRamSize];
        int start = (pointer - SectorHeaderOffset) & BufferAddressMask;
        for (int i = 0; i < RawSectorSize; i++)
        {
            int address = (start + i) & BufferAddressMask;
            byte bit = (byte)(1 << (address & ByteBitMask));
            ref byte flags = ref ram[address >> ByteIndexShift];
            if ((errors[i >> ByteIndexShift] & (1 << (i & ByteBitMask))) != 0)
                flags |= bit;
            else
                flags &= unchecked((byte)~bit);
        }
    }
}
