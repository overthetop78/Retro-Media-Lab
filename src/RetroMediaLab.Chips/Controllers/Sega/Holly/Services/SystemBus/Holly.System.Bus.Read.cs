using System.Diagnostics;
using System.IO;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed partial class Holly
{
    public uint Read(uint address)
    {
        uint value = Registers.Read<uint>(address);
#if HOLLY_REGISTER_TRACE
        if ((address & HollyBusConstants.DmaCounterMask) != Holly.SB_MDST_addr)
            Debug.WriteLine($"{HollyDiagnostics.RegisterReadPrefix}{RegisterName(address)}{HollyDiagnostics.DotSeparator}{(((address >> 26) & 7) == 2 ? 'b' : (address & HollyBusConstants.SecondaryBusAddressBit) != 0 ? '1' : '0')}{HollyDiagnostics.EqualitySeparator}{value:x}");
#endif
        return value;
    }

}
