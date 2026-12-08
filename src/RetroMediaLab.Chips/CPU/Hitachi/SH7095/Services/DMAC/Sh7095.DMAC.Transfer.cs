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
            if ((control & 3) != 1 || ((control & 0x200) == 0 && !RequestedDma(channel))) continue;
            uint source = Io32(offset), destination = Io32(offset + 4), count = Io32(offset + 8) & 0xffffff;
            if (count == 0) count = 0x1000000;
            int sizeCode = (int)(control >> 10 & 3), size = sizeCode == 3 ? 4 : 1 << sizeCode;
            int sm = (int)(control >> 12 & 3), dm = (int)(control >> 14 & 3);
            uint sourceStep = unchecked((uint)(sm == 1 ? size : sm == 2 ? -size : 0));
            uint destinationStep = unchecked((uint)(dm == 1 ? size : dm == 2 ? -size : 0));
            if (((source | destination) & (uint)(size - 1)) != 0) { _io[0x1b3] |= 4; _dmaStatusRead &= unchecked((byte)~4); return false; }
            uint generation = _signalGeneration;
            uint physicalSource = source & C.PhysicalAddressMask;
            uint physicalDestination = destination & C.PhysicalAddressMask;
            switch (sizeCode)
            {
                case 0:
                    byte data = source == 0xfffffe05 ? ReadSerialDmaData() : _external.ReadDma8(physicalSource);
                    if (generation != _signalGeneration) return false;
                    if (destination == 0xfffffe03) WriteSerialDmaData(data);
                    else _external.Write8(physicalDestination, data);
                    break;
                case 1:
                    ushort word16 = _external.ReadDma16(physicalSource);
                    if (generation != _signalGeneration) return false;
                    _external.Write16(physicalDestination, word16);
                    break;
                case 2:
                    uint word32 = _external.ReadDma32(physicalSource);
                    if (generation != _signalGeneration) return false;
                    _external.Write32(physicalDestination, word32);
                    break;
                case 3:
                    Span<uint> block = stackalloc uint[4];
                    for (int i = 0; i < 4; i++)
                    {
                        block[i] = _external.ReadDma32(unchecked(source + (uint)(i * 4)) & C.PhysicalAddressMask);
                        if (generation != _signalGeneration) return false;
                    }
                    int words = (int)Math.Min(4u, count);
                    for (int i = 0; i < words; i++)
                    {
                        _external.Write32(destination & C.PhysicalAddressMask, block[i]);
                        if (generation != _signalGeneration) return false;
                        destination = unchecked(destination + destinationStep);
                    }
                    source = unchecked(source + 16);
                    count -= (uint)words;
                    break;
            }
            if (generation != _signalGeneration) return false;
            if (sizeCode != 3)
            {
                source = unchecked(source + sourceStep);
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
