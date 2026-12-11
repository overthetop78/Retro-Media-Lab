using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.MCE;
public sealed partial class MceGraphics
{
    public const int ContextSize = 28;
    private const int DotBank0 = 0, DotBank1 = 1;
    private const uint DotAddressMask = 0x1ffff;
    private const int PixelMask = 0x0f, HighPixelMask = 0xf0;
    private const int PixelBits = 4, PackedPixelAddressShift = 1, WordRamByteOrderXor = 1;
    private const int PriorityRegister = 1, PriorityRegisterShift = 3, PriorityMask = 3;
    private const int PriorityTableShift = 16, PreviousPixelTableShift = 8;
}
