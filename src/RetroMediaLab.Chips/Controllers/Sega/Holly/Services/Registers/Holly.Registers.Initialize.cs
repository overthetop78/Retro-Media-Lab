using System.Diagnostics;
using System.IO;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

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
        if ((ushort)data == HollyBusConstants.SystemResetSignature)
        {
            Trace.TraceInformation(HollyDiagnostics.SBHOLLYSystemResetRequested);
            _holly.Host.RequestReset();
        }
    }

    private void WriteSuspend(uint registerAddress, uint data)
    {
        ref uint register = ref _holly.Register32(registerAddress);
        register = (register & HollyBusConstants.ClearStartBitMask) | (data & 1);
    }

    internal override void Initialize()
    {
        base.Initialize();
        SetReadWrite(SB_C2DSTAT_addr, sizeof(uint), HollyBusConstants.Channel2DestinationMask, HollyBusConstants.DmaRamAreaEnd);
        SetReadWrite(SB_C2DLEN_addr, sizeof(uint), HollyBusConstants.AlignedDmaLengthMask);
        SetReadWrite(SB_SDSTAW_addr, sizeof(uint), HollyBusConstants.SortRamAddressMask, HollyBusConstants.DmaRamProtectionBase);
        SetReadWrite(SB_SDBAAW_addr, sizeof(uint), HollyBusConstants.SortRamAddressMask, HollyBusConstants.DmaRamProtectionBase);
        SetReadWrite(SB_SDWLT_addr, sizeof(uint), 1);
        SetReadWrite(SB_SDLAS_addr, sizeof(uint), 1);
        SetReadOnly<uint>(SB_SDDIV_addr);
        SetReadWrite(SB_DBREQM_addr, sizeof(uint), 1);
        SetReadWrite(SB_BAVLWC_addr, sizeof(uint), HollyBusConstants.FiveBitMask);
        SetReadWrite(SB_C2DPRYC_addr, sizeof(uint), HollyBusConstants.FourBitMask);
        SetReadWrite(SB_C2DMAXL_addr, sizeof(uint), 3);
        SetReadOnly<uint>(SB_TFREM_addr);
        SetReadWrite(SB_LMMODE0_addr, sizeof(uint), 1);
        SetReadWrite(SB_LMMODE1_addr, sizeof(uint), 1);
        SetReadOnly<uint>(SB_FFST_addr, ReadFifoStatus);
        SetWriteOnly<uint>(SB_SFRES_addr, WriteSystemReset);
        SetReadOnly<uint>(SB_SBREV_addr);
        SetReadWrite(SB_RBSPLT_addr, sizeof(uint), HollyBusConstants.DmaLengthControlBit);
        SetReadWrite(SB_PDTNRM_addr, sizeof(uint), HollyBusConstants.NormalInterruptTriggerMask);
        SetReadWrite(SB_PDTEXT_addr, sizeof(uint), HollyBusConstants.FourBitMask);
        SetReadWrite(SB_G2DTNRM_addr, sizeof(uint), HollyBusConstants.NormalInterruptTriggerMask);
        SetReadWrite(SB_G2DTEXT_addr, sizeof(uint), HollyBusConstants.FourBitMask);
#if !STRICT_MODE
        SetReadWrite(SB_MDSTAR_addr, sizeof(uint), HollyBusConstants.PhysicalBurstAddressMask);
#endif
        SetReadWrite(SB_MDTSEL_addr, sizeof(uint), 1);
        SetReadWrite(SB_MSYS_addr, sizeof(uint), HollyBusConstants.MapleSystemWriteMask);
        SetReadOnly<uint>(SB_MST_addr);
        SetReadWrite(SB_MMSEL_addr, sizeof(uint), 1);
        SetReadOnly<uint>(SB_MTXDAD_addr);
        SetReadOnly<uint>(SB_MRXDAD_addr);
        SetReadOnly<uint>(SB_MRXDBD_addr);
        SetReadWrite(SB_GDSTAR_addr, sizeof(uint), HollyBusConstants.PhysicalBurstAddressMask);
        SetReadWrite(SB_GDLEN_addr, sizeof(uint), HollyBusConstants.TaAddressMask);
        SetReadWrite(SB_GDDIR_addr, sizeof(uint), 1);
        SetWriteOnly<uint>(SB_G1RRC_addr);
        SetWriteOnly<uint>(SB_G1RWC_addr);
        SetWriteOnly<uint>(SB_G1FRC_addr);
        SetWriteOnly<uint>(SB_G1FWC_addr);
        SetWriteOnly<uint>(SB_G1CRC_addr);
        SetWriteOnly<uint>(SB_G1CWC_addr);
        SetWriteOnly<uint>(SB_G1GDRC_addr);
        SetWriteOnly<uint>(SB_G1GDWC_addr);
        SetReadOnly<uint>(SB_G1SYSM_addr);
        SetWriteOnly<uint>(SB_G1CRDYC_addr);
        SetWriteOnly<uint>(SB_GDAPRO_addr);
        SetReadOnly<uint>(SB_GDSTARD_addr);
        SetReadOnly<uint>(SB_GDLEND_addr);
#if !STRICT_MODE
        SetReadWrite(SB_ADSTAG_addr, sizeof(uint), HollyBusConstants.PhysicalBurstAddressMask);
        SetReadWrite(SB_ADSTAR_addr, sizeof(uint), HollyBusConstants.PhysicalBurstAddressMask);
#endif
        SetReadWrite(SB_ADLEN_addr, sizeof(uint), HollyBusConstants.G2BurstAddressMask);
        SetReadWrite(SB_ADDIR_addr, sizeof(uint), 1);
        SetReadWrite(SB_ADTSEL_addr, sizeof(uint), 7);
        SetReadWrite(SB_ADEN_addr, sizeof(uint), 1);
        SetWriteHandler<uint>(SB_ADSUSP_addr, (_, data) => WriteSuspend(SB_ADSUSP_addr, data));
        SetReadWrite(SB_E1LEN_addr, sizeof(uint), HollyBusConstants.G2BurstAddressMask);
        SetReadWrite(SB_E1DIR_addr, sizeof(uint), 1);
        SetReadWrite(SB_E1TSEL_addr, sizeof(uint), 7);
        SetReadWrite(SB_E1EN_addr, sizeof(uint), 1);
        SetWriteHandler<uint>(SB_E1SUSP_addr, (_, data) => WriteSuspend(SB_E1SUSP_addr, data));
        SetReadWrite(SB_E2LEN_addr, sizeof(uint), HollyBusConstants.G2BurstAddressMask);
        SetReadWrite(SB_E2DIR_addr, sizeof(uint), 1);
        SetReadWrite(SB_E2TSEL_addr, sizeof(uint), 7);
        SetReadWrite(SB_E2EN_addr, sizeof(uint), 1);
        SetWriteHandler<uint>(SB_E2SUSP_addr, (_, data) => WriteSuspend(SB_E2SUSP_addr, data));
        SetReadWrite(SB_DDLEN_addr, sizeof(uint), HollyBusConstants.G2BurstAddressMask);
        SetReadWrite(SB_DDDIR_addr, sizeof(uint), 1);
        SetReadWrite(SB_DDTSEL_addr, sizeof(uint), 7);
        SetReadWrite(SB_DDEN_addr, sizeof(uint), 1);
        SetWriteHandler<uint>(SB_DDSUSP_addr, (_, data) => WriteSuspend(SB_DDSUSP_addr, data));
        SetReadOnly<uint>(SB_G2ID_addr);
        SetReadWrite(SB_G2DSTO_addr, sizeof(uint));
        SetReadWrite(SB_G2TRTO_addr, sizeof(uint));
        SetReadWrite(SB_G2MDMTO_addr, sizeof(uint), 8);
        SetReadWrite(SB_G2MDMW_addr, sizeof(uint), 8);
        SetReadOnly<uint>(SB_ADSTAGD_addr);
        SetReadOnly<uint>(SB_ADSTARD_addr);
        SetReadOnly<uint>(SB_ADLEND_addr);
        SetReadOnly<uint>(SB_E1STAGD_addr);
        SetReadOnly<uint>(SB_E1STARD_addr);
        SetReadOnly<uint>(SB_E1LEND_addr);
        SetReadOnly<uint>(SB_E2STAGD_addr);
        SetReadOnly<uint>(SB_E2STARD_addr);
        SetReadOnly<uint>(SB_E2LEND_addr);
        SetReadOnly<uint>(SB_DDSTAGD_addr);
        SetReadOnly<uint>(SB_DDSTARD_addr);
        SetReadOnly<uint>(SB_DDLEND_addr);
        SetReadWrite(SB_PDSTAP_addr, sizeof(uint), HollyBusConstants.PhysicalBurstAddressMask);
        SetReadWrite(SB_PDSTAR_addr, sizeof(uint), HollyBusConstants.PhysicalBurstAddressMask);
        SetReadWrite(SB_PDLEN_addr, sizeof(uint), HollyBusConstants.AlignedDmaLengthMask);
        SetReadWrite(SB_PDDIR_addr, sizeof(uint), 1);
        SetReadWrite(SB_PDTSEL_addr, sizeof(uint), 1);
        SetReadWrite(SB_PDEN_addr, sizeof(uint), 1);
        SetWriteOnly<uint>(SB_PDAPRO_addr, (_, value) =>
        {
            if ((value >> 16) == HollyBusConstants.PvrProtectionSignature)
                _holly.SB_PDAPRO = value & HollyBusConstants.ProtectionRangeMask;
        });
        SetReadOnly<uint>(SB_PDSTAPD_addr);
        SetReadOnly<uint>(SB_PDSTARD_addr);
        SetReadOnly<uint>(SB_PDLEND_addr);
        SetWriteOnly<uint>(HollyBusConstants.UndocumentedRegister005F74E4, WriteGdRomUnlock);
        SetWriteOnly<uint>(HollyBusConstants.UndocumentedRegister005F68A4, WriteZero);
        SetWriteOnly<uint>(HollyBusConstants.UndocumentedRegister005F68AC, WriteZero);
        SetWriteOnly<uint>(HollyBusConstants.UndocumentedRegister005F78A0, WriteZero);
        SetWriteOnly<uint>(HollyBusConstants.UndocumentedRegister005F78A4, WriteZero);
        SetWriteOnly<uint>(HollyBusConstants.UndocumentedRegister005F78A8, WriteZero);
        SetWriteOnly<uint>(HollyBusConstants.UndocumentedRegister005F78AC, WriteZero);
        SetWriteOnly<uint>(HollyBusConstants.UndocumentedRegister005F78B0, WriteZero);
        SetWriteOnly<uint>(HollyBusConstants.UndocumentedRegister005F78B4, WriteZero);
        SetWriteOnly<uint>(HollyBusConstants.UndocumentedRegister005F78B8, WriteZero);
        Reset();
    }
}
