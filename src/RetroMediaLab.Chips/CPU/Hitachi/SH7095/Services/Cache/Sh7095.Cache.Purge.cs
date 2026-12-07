using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void Purge(uint address) { _fetchMapVersion++; int set = (int)(address >> 4 & 63); for (int way = 0; way < 4; way++) if (_tags[way * 64 + set] == (address & C.PhysicalAddressMask) >> 10) _valid[way * 64 + set] = 0; }
}
