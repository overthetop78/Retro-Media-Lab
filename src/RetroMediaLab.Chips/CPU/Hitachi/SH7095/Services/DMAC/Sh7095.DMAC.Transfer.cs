using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private bool TransferDma()
    {
        if ((_io[0x1b3] & 7) != 1) return false;
        int firstChannel = FirstDmaChannel;
        for (int candidate = 0; candidate < C.DmaChannelCount; candidate++)
        {
            int channel = (firstChannel + candidate) & 1;
            int offset = 0x180 + channel * 16; uint control = Io32(offset + 12);
            if ((control & 3) != 1 || ((control & 0x200) == 0 && !_dreq[channel])) continue;
            uint source = Io32(offset), destination = Io32(offset + 4), count = Io32(offset + 8) & 0xffffff;
            if (count == 0) count = 0x1000000;
            int sizeCode = (int)(control >> 10 & 3), size = sizeCode == 3 ? 4 : 1 << sizeCode;
            int burst = sizeCode == 3 ? (int)Math.Min(4u, count) : 1;
            int sm = (int)(control >> 12 & 3), dm = (int)(control >> 14 & 3);
            uint sourceStep = unchecked((uint)(sm == 1 ? size : sm == 2 ? -size : 0));
            uint destinationStep = unchecked((uint)(dm == 1 ? size : dm == 2 ? -size : 0));
            if (((source | destination) & (uint)(size - 1)) != 0) { _io[0x1b3] |= 4; return false; }
            Span<uint> block = sizeCode == 3 ? stackalloc uint[4] : Span<uint>.Empty;
            if (sizeCode == 3)
            {
                // SAR advances by 16 regardless of SM; even a partial final block reads four words.
                for (int word = 0; word < 4; word++)
                    block[word] = _external.ReadDma32(unchecked(source + (uint)(word * 4)) & C.PhysicalAddressMask);
                source = unchecked(source + 16);
            }
            for (int i = 0; i < burst; i++)
            {
                uint data = sizeCode == 3 ? block[i]
                    : size == 1 ? _external.ReadDma8(source & C.PhysicalAddressMask)
                    : size == 2 ? _external.ReadDma16(source & C.PhysicalAddressMask)
                    : _external.ReadDma32(source & C.PhysicalAddressMask);
                if (size == 1) _external.Write8(destination & C.PhysicalAddressMask, (byte)data);
                else if (size == 2) _external.Write16(destination & C.PhysicalAddressMask, (ushort)data);
                else _external.Write32(destination & C.PhysicalAddressMask, data);
                if (sizeCode != 3) source = unchecked(source + sourceStep);
                destination = unchecked(destination + destinationStep);
                count--;
            }
            SetIo32(offset, source); SetIo32(offset + 4, destination); SetIo32(offset + 8, count);
            if (count == 0) SetIo32(offset + 12, control | 2);
            _nextDmaChannel = channel ^ 1;
            return true;
        }
        return false;
    }
}
