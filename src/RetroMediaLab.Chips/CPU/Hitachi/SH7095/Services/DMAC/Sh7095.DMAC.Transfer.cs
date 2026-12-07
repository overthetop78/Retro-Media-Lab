using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private bool TransferDma()
    {
        for (int channel = 0; channel < C.DmaChannelCount; channel++)
        {
            int offset = 0x180 + channel * 16; uint control = Io32(offset + 12);
            if ((control & 3) != 1 || ((control & 0x200) == 0 && !_dreq[channel])) continue;
            uint source = Io32(offset), destination = Io32(offset + 4), count = Io32(offset + 8) & 0xffffff;
            if (count == 0) count = 0x1000000;
            int sizeCode = (int)(control >> 10 & 3), size = sizeCode == 3 ? 4 : 1 << sizeCode;
            int burst = sizeCode == 3 ? (int)Math.Min(4u, count) : 1;
            for (int i = 0; i < burst; i++)
            {
                if (((source | destination) & (uint)(size - 1)) != 0) { _io[0x1b3] |= 4; return false; }
                uint data = size == 1 ? _external.ReadDma8(source & 0x1fffffff) : size == 2 ? _external.ReadDma16(source & 0x1fffffff) : _external.ReadDma32(source & 0x1fffffff);
                if (size == 1) _external.Write8(destination & 0x1fffffff, (byte)data);
                else if (size == 2) _external.Write16(destination & 0x1fffffff, (ushort)data); else _external.Write32(destination & 0x1fffffff, data);
                int sm = (int)(control >> 12 & 3), dm = (int)(control >> 14 & 3);
                source = unchecked(source + (uint)(sm == 1 ? size : sm == 2 ? -size : 0));
                destination = unchecked(destination + (uint)(dm == 1 ? size : dm == 2 ? -size : 0)); count--;
            }
            SetIo32(offset, source); SetIo32(offset + 4, destination); SetIo32(offset + 8, count);
            if (count == 0) SetIo32(offset + 12, control | 2);
            return true;
        }
        return false;
    }
}
