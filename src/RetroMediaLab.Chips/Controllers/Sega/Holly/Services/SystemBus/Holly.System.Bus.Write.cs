using System.Diagnostics;
using System.IO;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed partial class Holly
{
    public void Write(uint address, uint data)
    {
#if HOLLY_REGISTER_TRACE
        Debug.WriteLine($"{HollyDiagnostics.RegisterWritePrefix}{RegisterName(address)}{HollyDiagnostics.DotSeparator}{(((address >> 26) & 7) == 2 ? 'b' : (address & HollyBusConstants.SecondaryBusAddressBit) != 0 ? '1' : '0')}{HollyDiagnostics.AssignmentSeparator}{data:x}");
#endif
        Registers.Write(address, data);
    }

}
