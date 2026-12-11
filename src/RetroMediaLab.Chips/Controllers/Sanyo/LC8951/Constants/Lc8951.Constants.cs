using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
public sealed partial class Lc8951
{
    public const int ContextSize = 2 + 8 + 2 + 8 + 4 + 8 + 0x4000 + 2352 + 1;
}
