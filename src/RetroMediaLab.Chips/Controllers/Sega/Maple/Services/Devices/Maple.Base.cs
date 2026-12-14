using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

public abstract unsafe partial class MapleBase : MapleDevice
{
    protected byte* DmaBufferOut;

    protected uint* DmaCountOut;

    protected MapleMessage* InMessage;

    protected byte* DmaBufferIn;

    protected uint DmaCountIn;

}
