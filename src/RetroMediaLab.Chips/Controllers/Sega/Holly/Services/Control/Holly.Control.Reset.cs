using System.Diagnostics;
using System.IO;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed partial class Holly
{
    public void Reset(bool hard, Action<bool>? resetExternalPorts = null)
    {
        if (hard)
        {
            Registers.Reset();
            SB_SBREV = HollyBusConstants.SystemBusRevision;
            SB_G2ID = HollyBusConstants.G2Identity;
            SB_G1SYSM = (0u << 4) | 1;
            SB_TFREM = 8;
            SB_PDAPRO = HollyBusConstants.DefaultProtectionRange;
            SB_GDAPRO = HollyBusConstants.DefaultProtectionRange;
        }
        SB_ISTNRM = 0;
        SB_ISTNRM1 = 0;
        Host.ResetSystemPorts(hard);
        Interrupts.Reset(hard);
        if (resetExternalPorts is null)
            G1.Reset(hard);
        else
            resetExternalPorts(hard);
        PvrDma.Reset(hard);
        MapleDma.Reset(hard);
        Maple.Reset(hard);
        G2.Reset(hard);
        Host.SynchronizeExternalInterrupts();
    }

}
