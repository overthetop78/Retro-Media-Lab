using RetroMediaLab.Chips.Controllers.Sega.SMPC;
using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;
using static RetroMediaLab.Chips.Controllers.Sega.SCU.ScuRegisters;

namespace RetroMediaLab.Chips.Controllers.Sega.SCU;


internal sealed partial class Scu
{

    public void SendStartFactor(ScuRegisters.Dxmd.StartingFactorSelect sfs)
    {
        foreach (ref DmaConfiguration dc in CollectionsMarshal.AsSpan(_dmaQueue))
        {
            if (dc.Status == DmaStatus.WaitingStartFactor)
            {
                if (dc.StartingFactorSelect == sfs) { dc.Status = DmaStatus.Queued; }
            }
        }

        if (_dmaQueue.Count != 0) { ActivateDma(); }
    }

    private void InitializeRegisters()
    {

        const uint addressAddDefaultValue = 0x101;
        _regs.d0ad                               = addressAddDefaultValue;
        _regs.d1ad                               = addressAddDefaultValue;
        _regs.d2ad                               = addressAddDefaultValue;
        _regs.d0en                               = 0;
        _regs.d1en                               = 0;
        _regs.d2en                               = 0;
        const uint modeDefaultValue = 0x7;
        _regs.d0md                               = modeDefaultValue;
        _regs.d1md                               = modeDefaultValue;
        _regs.d2md                               = modeDefaultValue;
        WriteBackingRegister(DmaForcedStop, 0x00000000);
        WriteBackingRegister(DmaStatusRegister, 0x00000000);

        WriteBackingRegister(DspProgramControlPort, 0x00000000);
        WriteBackingRegister(DspDataRamAddressPort, 0x00000000);
        WriteBackingRegister(DspDataRamDataPort, 0x00000000);

        _regs.t1md = 0;

        const uint interruptMaskDefaultValue = 0xBFFF;
        _regs.ims                                   = interruptMaskDefaultValue;
        _regs.ist                                   = 0;

        WriteBackingRegister(ABusInterruptAcknowledge, 0x00000000);
        WriteBackingRegister(ABusSetRegister, 0x00000000);
        WriteBackingRegister((ABusSetRegister + 4), 0x00000000);
        WriteBackingRegister(ABusRefreshRegister, 0x00000000);

        WriteBackingRegister(ScuSdramSelectRegister, 0x00000000);
        WriteBackingRegister(ScuVersionRegister, 0x00000000);
    }
}
