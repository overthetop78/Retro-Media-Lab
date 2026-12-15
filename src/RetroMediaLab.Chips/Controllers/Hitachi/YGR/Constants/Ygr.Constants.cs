using RetroMediaLab.Chips.Controllers.Hitachi.YGR;
using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR;


public sealed partial class Ygr{
    private const int FifoSize = 4096;
    private const int FifoMask = FifoSize - 1;
}
