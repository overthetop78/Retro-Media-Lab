using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
public sealed partial class Lc8951
{
    public const int LegacyContextSize = 2 + 4 * ContextRegisterBytes + ControlRegisterCount + HeaderBufferSize + StatusRegisterCount + CycleCounterCount * ContextCycleBytes + BufferCapacity + RawSectorSize + 1;
    private const int ExtendedHeaderSize = 16;
    private const int HostContextSize = 64;
    private const int SerialContextSize = SerialFrameOffset + RawSectorSize + SerialErrorBytes;
    public const int ContextSize = LegacyContextSize + ExtendedHeaderSize + HostContextSize + SerialContextSize + DecoderContextSize;
}
