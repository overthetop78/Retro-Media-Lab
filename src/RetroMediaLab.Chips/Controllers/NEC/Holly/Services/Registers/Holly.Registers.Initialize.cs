using System.Diagnostics;
using System.IO;
using static RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

internal sealed partial class HollyRegisters
{
    private void WriteZero(uint address, uint data)
    {
        if (data != 0)
            Trace.TraceInformation($"{HollyDiagnostics.ERRORNonZeroWriteOnRegisterOffset}{address - SB_BASE:x}{HollyDiagnostics.Data}{data:x}");
    }

    private void WriteGdRomUnlock(uint address, uint data)
    {
        if (data != 0 && data != HollyBusConstants.GdRomUnlockMask && data != HollyBusConstants.GdRomUnlockCommand1 && data != HollyBusConstants.GdRomUnlockCommand2 && data != HollyBusConstants.GdRomUnlockShortMask)
            Trace.TraceWarning($"{HollyDiagnostics.ERRORUnexpectedGDROMUnlockCode}{data:x}");
    }

    private uint ReadFifoStatus(uint address) => 0;

    private void WriteSystemReset(uint address, uint data)
    {
#if RML_DYNAREC_COUNTERS
        _holly.ObserveResetWrite?.Invoke(address, data);
#endif
        if ((ushort)data == HollyBusConstants.SystemResetSignature)
        {
            Trace.TraceInformation(HollyDiagnostics.SBHOLLYSystemResetRequested);
            _holly.Host.RequestReset();
        }
    }

    internal void Initialize()
    {
        System.Array.Clear(_entries);
        SetReadWrite(SB_C2DSTAT_addr, HollyBusConstants.Channel2DestinationMask, HollyBusConstants.DmaRamAreaEnd);
        SetReadWrite(SB_C2DLEN_addr, HollyBusConstants.AlignedDmaLengthMask);
        SetReadWrite(SB_SDSTAW_addr, HollyBusConstants.SortRamAddressMask, HollyBusConstants.DmaRamProtectionBase);
        SetReadWrite(SB_SDBAAW_addr, HollyBusConstants.SortRamAddressMask, HollyBusConstants.DmaRamProtectionBase);
        SetReadWrite(SB_SDWLT_addr, 1);
        SetReadWrite(SB_SDLAS_addr, 1);
        SetReadOnly(SB_SDDIV_addr);
        SetReadWrite(SB_DBREQM_addr, 1);
        SetReadWrite(SB_BAVLWC_addr, HollyBusConstants.FiveBitMask);
        SetReadWrite(SB_C2DPRYC_addr, HollyBusConstants.FourBitMask);
        SetReadWrite(SB_C2DMAXL_addr, 3);
        SetReadOnly(SB_TFREM_addr);
        SetReadWrite(SB_LMMODE0_addr, 1);
        SetReadWrite(SB_LMMODE1_addr, 1);
        SetReadOnly(SB_FFST_addr, ReadFifoStatus);
        SetWriteOnly(SB_SFRES_addr, WriteSystemReset);
        SetReadOnly(SB_SBREV_addr);
        SetReadWrite(SB_RBSPLT_addr, HollyBusConstants.DmaLengthControlBit);
        SetReadWrite(SB_PDTNRM_addr, HollyBusConstants.NormalInterruptTriggerMask);
        SetReadWrite(SB_PDTEXT_addr, HollyBusConstants.FourBitMask);
        SetReadWrite(SB_G2DTNRM_addr, HollyBusConstants.NormalInterruptTriggerMask);
        SetReadWrite(SB_G2DTEXT_addr, HollyBusConstants.FourBitMask);
#if !STRICT_MODE
        SetReadWrite(SB_MDSTAR_addr, HollyBusConstants.PhysicalBurstAddressMask);
#endif
        SetReadWrite(SB_MDTSEL_addr, 1);
        SetReadWrite(SB_MSYS_addr, HollyBusConstants.MapleSystemWriteMask);
        SetReadOnly(SB_MST_addr);
        SetReadWrite(SB_MMSEL_addr, 1);
        SetReadOnly(SB_MTXDAD_addr);
        SetReadOnly(SB_MRXDAD_addr);
        SetReadOnly(SB_MRXDBD_addr);
        SetReadWrite(SB_GDSTAR_addr, HollyBusConstants.PhysicalBurstAddressMask);
        SetReadWrite(SB_GDLEN_addr, HollyBusConstants.TaAddressMask);
        SetReadWrite(SB_GDDIR_addr, 1);
        SetWriteOnly(SB_G1RRC_addr);
        SetWriteOnly(SB_G1RWC_addr);
        SetWriteOnly(SB_G1FRC_addr);
        SetWriteOnly(SB_G1FWC_addr);
        SetWriteOnly(SB_G1CRC_addr);
        SetWriteOnly(SB_G1CWC_addr);
        SetWriteOnly(SB_G1GDRC_addr);
        SetWriteOnly(SB_G1GDWC_addr);
        SetReadOnly(SB_G1SYSM_addr);
        SetWriteOnly(SB_G1CRDYC_addr);
        SetWriteOnly(SB_GDAPRO_addr);
        SetReadOnly(SB_GDSTARD_addr);
        SetReadOnly(SB_GDLEND_addr);
#if !STRICT_MODE
        SetReadWrite(SB_ADSTAG_addr, HollyBusConstants.PhysicalBurstAddressMask);
        SetReadWrite(SB_ADSTAR_addr, HollyBusConstants.PhysicalBurstAddressMask);
#endif
        SetReadWrite(SB_ADLEN_addr, HollyBusConstants.G2BurstAddressMask);
        SetReadWrite(SB_ADDIR_addr, 1);
        SetReadWrite(SB_ADTSEL_addr, 7);
        SetReadWrite(SB_ADEN_addr, 1);
        SetHandlers(SB_ADSUSP_addr, _holly.G2.ReadSuspend, _holly.G2.WriteSuspend);
        SetReadWrite(SB_E1LEN_addr, HollyBusConstants.G2BurstAddressMask);
        SetReadWrite(SB_E1DIR_addr, 1);
        SetReadWrite(SB_E1TSEL_addr, 7);
        SetReadWrite(SB_E1EN_addr, 1);
        SetHandlers(SB_E1SUSP_addr, _holly.G2.ReadSuspend, _holly.G2.WriteSuspend);
        SetReadWrite(SB_E2LEN_addr, HollyBusConstants.G2BurstAddressMask);
        SetReadWrite(SB_E2DIR_addr, 1);
        SetReadWrite(SB_E2TSEL_addr, 7);
        SetReadWrite(SB_E2EN_addr, 1);
        SetHandlers(SB_E2SUSP_addr, _holly.G2.ReadSuspend, _holly.G2.WriteSuspend);
        SetReadWrite(SB_DDLEN_addr, HollyBusConstants.G2BurstAddressMask);
        SetReadWrite(SB_DDDIR_addr, 1);
        SetReadWrite(SB_DDTSEL_addr, 7);
        SetReadWrite(SB_DDEN_addr, 1);
        SetHandlers(SB_DDSUSP_addr, _holly.G2.ReadSuspend, _holly.G2.WriteSuspend);
        SetReadOnly(SB_G2ID_addr);
        SetReadWrite(SB_G2DSTO_addr);
        SetReadWrite(SB_G2TRTO_addr);
        SetReadWrite(SB_G2MDMTO_addr, 8);
        SetReadWrite(SB_G2MDMW_addr, 8);
        SetReadOnly(SB_ADSTAGD_addr);
        SetReadOnly(SB_ADSTARD_addr);
        SetReadOnly(SB_ADLEND_addr);
        SetReadOnly(SB_E1STAGD_addr);
        SetReadOnly(SB_E1STARD_addr);
        SetReadOnly(SB_E1LEND_addr);
        SetReadOnly(SB_E2STAGD_addr);
        SetReadOnly(SB_E2STARD_addr);
        SetReadOnly(SB_E2LEND_addr);
        SetReadOnly(SB_DDSTAGD_addr);
        SetReadOnly(SB_DDSTARD_addr);
        SetReadOnly(SB_DDLEND_addr);
        SetReadWrite(SB_PDSTAP_addr, HollyBusConstants.PhysicalBurstAddressMask);
        SetReadWrite(SB_PDSTAR_addr, HollyBusConstants.PhysicalBurstAddressMask);
        SetReadWrite(SB_PDLEN_addr, HollyBusConstants.AlignedDmaLengthMask);
        SetReadWrite(SB_PDDIR_addr, 1);
        SetReadWrite(SB_PDTSEL_addr, 1);
        SetReadWrite(SB_PDEN_addr, 1);
        SetWriteOnly(SB_PDAPRO_addr, (_, value) =>
        {
            if ((value >> 16) == HollyBusConstants.PvrProtectionSignature)
                _holly.SB_PDAPRO = value & HollyBusConstants.ProtectionRangeMask;
        });
        SetReadOnly(SB_PDSTAPD_addr);
        SetReadOnly(SB_PDSTARD_addr);
        SetReadOnly(SB_PDLEND_addr);
        SetWriteOnly(HollyBusConstants.UndocumentedRegister005F74E4, WriteGdRomUnlock);
        SetWriteOnly(HollyBusConstants.UndocumentedRegister005F68A4, WriteZero);
        SetWriteOnly(HollyBusConstants.UndocumentedRegister005F68AC, WriteZero);
        SetWriteOnly(HollyBusConstants.UndocumentedRegister005F78A0, WriteZero);
        SetWriteOnly(HollyBusConstants.UndocumentedRegister005F78A4, WriteZero);
        SetWriteOnly(HollyBusConstants.UndocumentedRegister005F78A8, WriteZero);
        SetWriteOnly(HollyBusConstants.UndocumentedRegister005F78AC, WriteZero);
        SetWriteOnly(HollyBusConstants.UndocumentedRegister005F78B0, WriteZero);
        SetWriteOnly(HollyBusConstants.UndocumentedRegister005F78B4, WriteZero);
        SetWriteOnly(HollyBusConstants.UndocumentedRegister005F78B8, WriteZero);
        Reset();
    }
}
