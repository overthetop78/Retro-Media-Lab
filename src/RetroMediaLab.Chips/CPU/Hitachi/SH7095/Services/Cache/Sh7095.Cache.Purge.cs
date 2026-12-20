using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void Purge(uint address)
    {
        int set = (int)((address >> 4) & 63);
        uint tag = (address & Sh7095Constants.PhysicalAddressMask) >> 10;
        bool changed = false;
        for (int line = set; line < 256; line += 64)
        {
            if (_valid[line] == 0 || _tags[line] != tag) continue;
            _valid[line] = 0; changed = true;
        }
        if (changed) _fetchMapVersion++;
    }
}
