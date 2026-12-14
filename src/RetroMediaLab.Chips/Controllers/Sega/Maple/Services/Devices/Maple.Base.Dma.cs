using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

public abstract unsafe partial class MapleBase
{

    protected uint Dma(uint command, uint* input, uint inputLength, uint* output, ref uint outputLength)
    {
        fixed (uint* count = &outputLength)
        {
            DmaBufferOut = (byte*)output;
            DmaCountOut = count;
            DmaBufferIn = (byte*)input;
            DmaCountIn = inputLength;
            return Dma(command);
        }
    }


    protected abstract uint Dma(uint command);


    public override uint RawDma(uint* input, uint inputLength, uint* output)
    {
        InMessage = (MapleMessage*)input;
        uint command = input[0] & 0xff;
        uint recipient = (input[0] >> 8) & 0xff;
        uint sender = (input[0] >> 16) & 0xff;
        uint outputLength = 0;
        uint response = Dma(command, input + 1, inputLength - 4, output + 1, ref outputLength);
        if ((recipient & 0x20) != 0)
            recipient |= MapleDeviceHelper.GetAttachedDevices(Bus, BusId);
        Sh4HostRuntime.Verify((byte)(outputLength / 4) * 4 == outputLength, "output frame length");
        output[0] = response | (sender << 8) | (recipient << 16) | ((outputLength / 4) << 24);
        return outputLength + 4;
    }

}
